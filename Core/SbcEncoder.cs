namespace DS4Hub.Core;

/// <summary>
/// Pure C# Bluetooth A2DP SBC (Subband Codec) encoder configured for DualShock 4 Bluetooth HID audio:
/// 32 kHz, 8 subbands, 16 blocks, SNR bit allocation.
/// - Joint Stereo (AUX Headphones): bitpool 48 -> 109-byte frames (2 frames = 218 B per 8 ms HID 0x14).
/// - Mono (Internal Speaker): bitpool 24 -> 56-byte frames (4 frames = 224 B per 16 ms HID 0x14).
/// </summary>
public sealed class SbcEncoder
{
    public const int SampleRate = 32000;
    public const int Subbands = 8;
    public const int Blocks = 16;
    public const int SamplesPerFrame = Blocks * Subbands; // 128 samples/channel = 4.0 ms at 32 kHz
    public const int JointStereoBitpool = 48;
    public const int MonoBitpool = 24;
    public const int JointStereoFrameBytes = 109; // 4 + 8 + ceil((8 + 16*48)/8)
    public const int MonoFrameBytes = 56;         // 4 + 4 + (16*24)/8 (native DS4 speaker frame size)

    // Bluetooth A2DP Specification Table 12.24: Proto_8_80 analysis filter coefficients
    private static readonly double[] Proto8 =
    {
         0.00000000E+00,  1.56575398E-04,  3.43256425E-04,  5.54620202E-04,
         8.23919506E-04,  1.13992507E-03,  1.47640169E-03,  1.78371725E-03,
         2.01182542E-03,  2.10371989E-03,  1.99454554E-03,  1.61656283E-03,
         9.02154502E-04, -1.78805361E-04, -1.64973098E-03, -3.49717454E-03,
         5.65949473E-03,  8.02941163E-03,  1.04584443E-02,  1.27472335E-02,
         1.46525263E-02,  1.59045603E-02,  1.62208471E-02,  1.53184106E-02,
         1.29371806E-02,  8.85757540E-03,  2.92408442E-03, -4.91578024E-03,
        -1.46404076E-02, -2.61098752E-02, -3.90751381E-02, -5.31873032E-02,
         6.79989431E-02,  8.29847578E-02,  9.75753918E-02,  1.11196689E-01,
         1.23264548E-01,  1.33264415E-01,  1.40753505E-01,  1.45389847E-01,
         1.46955068E-01,  1.45389847E-01,  1.40753505E-01,  1.33264415E-01,
         1.23264548E-01,  1.11196689E-01,  9.75753918E-02,  8.29847578E-02,
        -6.79989431E-02, -5.31873032E-02, -3.90751381E-02, -2.61098752E-02,
        -1.46404076E-02, -4.91578024E-03,  2.92408442E-03,  8.85757540E-03,
         1.29371806E-02,  1.53184106E-02,  1.62208471E-02,  1.59045603E-02,
         1.46525263E-02,  1.27472335E-02,  1.04584443E-02,  8.02941163E-03,
        -5.65949473E-03, -3.49717454E-03, -1.64973098E-03, -1.78805361E-04,
         9.02154502E-04,  1.61656283E-03,  1.99454554E-03,  2.10371989E-03,
         2.01182542E-03,  1.78371725E-03,  1.47640169E-03,  1.13992507E-03,
         8.23919506E-04,  5.54620202E-04,  3.43256425E-04,  1.56575398E-04
    };

    private static readonly double[,] CosMatrix = BuildCosMatrix();
    private static readonly byte[] Crc8Table = BuildCrc8Table();

    // Per-channel 80-sample polyphase analysis FIFO
    private readonly double[][] _x = { new double[80], new double[80] };
    private readonly double[] _y = new double[16];
    private readonly double[,,] _sbSamples = new double[2, Blocks, Subbands];
    private readonly double[] _midTmp = new double[Blocks];
    private readonly double[] _sideTmp = new double[Blocks];
    private readonly int[,] _scaleFactors = new int[2, Subbands];
    private readonly int[,] _bits = new int[2, Subbands];
    private readonly byte[] _crcBuf = new byte[12];

    public void Reset()
    {
        Array.Clear(_x[0]);
        Array.Clear(_x[1]);
    }

    /// <summary>
    /// Encodes 128 interleaved stereo 16-bit PCM frames (256 shorts) into 1 SBC frame.
    /// Returns the number of bytes written (109 for Joint Stereo, 104 for Mono).
    /// </summary>
    public int EncodeFrame(ReadOnlySpan<short> stereoPcm128, Span<byte> output, bool mono = false)
    {
        int channels = mono ? 1 : 2;
        int frameBytes = mono ? MonoFrameBytes : JointStereoFrameBytes;
        output[..frameBytes].Clear();

        // 1. 8-subband polyphase analysis filterbank across 16 blocks
        for (int blk = 0; blk < Blocks; blk++)
        {
            int sampleBase = blk * Subbands;
            for (int ch = 0; ch < channels; ch++)
            {
                double[] x = _x[ch];
                Array.Copy(x, 0, x, 8, 72);
                if (mono)
                {
                    for (int i = 0; i < Subbands; i++)
                    {
                        int idx = (sampleBase + i) * 2;
                        x[7 - i] = (stereoPcm128[idx] + stereoPcm128[idx + 1]) * 0.5;
                    }
                }
                else
                {
                    for (int i = 0; i < Subbands; i++)
                    {
                        x[7 - i] = stereoPcm128[(sampleBase + i) * 2 + ch];
                    }
                }

                for (int i = 0; i < 16; i++)
                {
                    _y[i] = Proto8[i] * x[i]
                          + Proto8[i + 16] * x[i + 16]
                          + Proto8[i + 32] * x[i + 32]
                          + Proto8[i + 48] * x[i + 48]
                          + Proto8[i + 64] * x[i + 64];
                }

                for (int k = 0; k < Subbands; k++)
                {
                    double sum = 0.0;
                    for (int i = 0; i < 16; i++)
                        sum += CosMatrix[k, i] * _y[i];
                    _sbSamples[ch, blk, k] = sum;
                }
            }
        }

        // 2. Scale factors (+ Joint Stereo mid/side selection for subbands 0..6)
        byte joinByte = 0;
        for (int sb = 0; sb < Subbands; sb++)
        {
            for (int ch = 0; ch < channels; ch++)
                _scaleFactors[ch, sb] = ComputeScaleFactor(ch, sb);

            if (!mono && sb < Subbands - 1)
            {
                double maxM = 0.0, maxS = 0.0;
                for (int blk = 0; blk < Blocks; blk++)
                {
                    double l = _sbSamples[0, blk, sb];
                    double r = _sbSamples[1, blk, sb];
                    double m = (l + r) * 0.5;
                    double s = (l - r) * 0.5;
                    _midTmp[blk] = m;
                    _sideTmp[blk] = s;
                    double am = Math.Abs(m);
                    double aS = Math.Abs(s);
                    if (am > maxM) maxM = am;
                    if (aS > maxS) maxS = aS;
                }

                int sfM = PeakToScaleFactor(maxM);
                int sfS = PeakToScaleFactor(maxS);
                if (sfM + sfS < _scaleFactors[0, sb] + _scaleFactors[1, sb])
                {
                    joinByte |= (byte)(1 << (7 - sb));
                    _scaleFactors[0, sb] = sfM;
                    _scaleFactors[1, sb] = sfS;
                    for (int blk = 0; blk < Blocks; blk++)
                    {
                        _sbSamples[0, blk, sb] = _midTmp[blk];
                        _sbSamples[1, blk, sb] = _sideTmp[blk];
                    }
                }
            }
        }

        // 3. Bit allocation (A2DP Spec 12.6.3 - SNR allocation method)
        int bitpool = mono ? MonoBitpool : JointStereoBitpool;
        ComputeBitAllocation(channels, bitpool);

        // 4. Write header + CRC-8
        // Byte 1: 32kHz (0x40) | 16 blocks (0x30) | channel mode (0x0C Joint / 0x00 Mono) | SNR (0x02) | 8 subbands (0x01)
        byte hdr1 = mono ? (byte)0x73 : (byte)0x7F;
        byte hdr2 = (byte)bitpool;

        output[0] = 0x9C; // SBC Syncword
        output[1] = hdr1;
        output[2] = hdr2;

        int pos = 4;
        int crcLen = 0;
        _crcBuf[crcLen++] = hdr1;
        _crcBuf[crcLen++] = hdr2;

        if (!mono)
        {
            output[pos++] = joinByte;
            _crcBuf[crcLen++] = joinByte;
        }

        for (int ch = 0; ch < channels; ch++)
        {
            for (int sb = 0; sb < Subbands; sb += 2)
            {
                byte packed = (byte)(((_scaleFactors[ch, sb] & 0x0F) << 4) | (_scaleFactors[ch, sb + 1] & 0x0F));
                output[pos++] = packed;
                _crcBuf[crcLen++] = packed;
            }
        }

        output[3] = ComputeCrc8(_crcBuf, crcLen);

        // 5. Quantize and pack subband samples MSB-first
        int bitPos = pos * 8;
        for (int blk = 0; blk < Blocks; blk++)
        {
            for (int ch = 0; ch < channels; ch++)
            {
                for (int sb = 0; sb < Subbands; sb++)
                {
                    int b = _bits[ch, sb];
                    if (b <= 0) continue;

                    int levels = (1 << b) - 1;
                    double scale = 1 << (_scaleFactors[ch, sb] + 1);
                    double normalized = _sbSamples[ch, blk, sb] / scale;
                    int q = (int)Math.Floor((normalized + 1.0) * 0.5 * levels);
                    if (q < 0) q = 0;
                    else if (q >= levels) q = levels - 1;

                    WriteBits(output, ref bitPos, (uint)q, b);
                }
            }
        }

        return frameBytes;
    }

    private int ComputeScaleFactor(int ch, int sb)
    {
        double maxAbs = 0.0;
        for (int blk = 0; blk < Blocks; blk++)
        {
            double a = Math.Abs(_sbSamples[ch, blk, sb]);
            if (a > maxAbs) maxAbs = a;
        }
        return PeakToScaleFactor(maxAbs);
    }

    private static int PeakToScaleFactor(double maxAbs)
    {
        int sf = 0;
        while (sf < 15 && (double)(2u << sf) <= maxAbs)
            sf++;
        return sf;
    }

    private void ComputeBitAllocation(int channels, int bitpool)
    {
        int maxBitneed = 0;
        for (int ch = 0; ch < channels; ch++)
        {
            for (int sb = 0; sb < Subbands; sb++)
            {
                int bn = _scaleFactors[ch, sb]; // SNR mode: bitneed == scalefactor
                if (bn > maxBitneed) maxBitneed = bn;
            }
        }

        int bitcount = 0;
        int slicecount = 0;
        int bitslice = maxBitneed + 1;

        do
        {
            bitslice--;
            bitcount += slicecount;
            slicecount = 0;
            for (int ch = 0; ch < channels; ch++)
            {
                for (int sb = 0; sb < Subbands; sb++)
                {
                    int bn = _scaleFactors[ch, sb];
                    if (bn > bitslice + 1 && bn < bitslice + 16)
                        slicecount++;
                    else if (bn == bitslice + 1)
                        slicecount += 2;
                }
            }
        }
        while (bitcount + slicecount < bitpool);

        if (bitcount + slicecount == bitpool)
        {
            bitcount += slicecount;
            bitslice--;
        }

        for (int ch = 0; ch < channels; ch++)
        {
            for (int sb = 0; sb < Subbands; sb++)
            {
                int bn = _scaleFactors[ch, sb];
                if (bn < bitslice + 2)
                    _bits[ch, sb] = 0;
                else
                    _bits[ch, sb] = Math.Min(bn - bitslice, 16);
            }
        }

        // Pass 1: distribute remaining bits
        int sbIdx = 0;
        while (bitcount < bitpool && sbIdx < Subbands)
        {
            for (int ch = 0; ch < channels && bitcount < bitpool; ch++)
            {
                if (_bits[ch, sbIdx] >= 2 && _bits[ch, sbIdx] < 16)
                {
                    _bits[ch, sbIdx]++;
                    bitcount++;
                }
                else if (_scaleFactors[ch, sbIdx] == bitslice + 1 && bitpool > bitcount + 1)
                {
                    _bits[ch, sbIdx] = 2;
                    bitcount += 2;
                }
            }
            sbIdx++;
        }

        // Pass 2: fill any single remaining bit
        sbIdx = 0;
        while (bitcount < bitpool && sbIdx < Subbands)
        {
            for (int ch = 0; ch < channels && bitcount < bitpool; ch++)
            {
                if (_bits[ch, sbIdx] < 16)
                {
                    _bits[ch, sbIdx]++;
                    bitcount++;
                }
            }
            sbIdx++;
        }
    }

    private static void WriteBits(Span<byte> buf, ref int bitPos, uint value, int bitCount)
    {
        for (int i = bitCount - 1; i >= 0; i--)
        {
            if (((value >> i) & 1u) != 0)
            {
                buf[bitPos >> 3] |= (byte)(1 << (7 - (bitPos & 7)));
            }
            bitPos++;
        }
    }

    private static byte ComputeCrc8(byte[] data, int length)
    {
        byte crc = 0x0F;
        for (int i = 0; i < length; i++)
            crc = Crc8Table[crc ^ data[i]];
        return crc;
    }

    private static byte[] BuildCrc8Table()
    {
        var table = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            int crc = i;
            for (int b = 0; b < 8; b++)
            {
                if ((crc & 0x80) != 0)
                    crc = ((crc << 1) ^ 0x1D) & 0xFF;
                else
                    crc = (crc << 1) & 0xFF;
            }
            table[i] = (byte)crc;
        }
        return table;
    }

    private static double[,] BuildCosMatrix()
    {
        var m = new double[Subbands, 16];
        for (int k = 0; k < Subbands; k++)
        {
            for (int i = 0; i < 16; i++)
            {
                m[k, i] = Math.Cos((k + 0.5) * (i - 4.0) * Math.PI / 8.0);
            }
        }
        return m;
    }
}
