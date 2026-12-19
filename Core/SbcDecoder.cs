namespace DS4Hub.Core;

/// <summary>
/// Pure C# Bluetooth SBC &amp; mSBC (Wideband Speech 16 kHz) decoder for DualShock 4
/// Bluetooth headset microphone input reports (0x11..0x19).
/// Supports both mSBC (syncword 0xAD, 57 bytes -> 120 mono samples @ 16 kHz) and
/// standard 8-subband SBC (syncword 0x9C). Every frame is CRC-8 verified before decoding.
/// </summary>
public sealed class SbcDecoder
{
    private const int MaxSubbands = 8;
    private const int MaxBlocks = 16;

    // A2DP Spec Table 12.18: 8-subband loudness bit-allocation offsets
    private static readonly int[,] Offset8 =
    {
        { -2, 0, 0, 0, 0, 0, 0, 1 },
        { -3, 0, 0, 0, 0, 0, 1, 2 },
        { -4, 0, 0, 0, 0, 0, 1, 2 },
        { -4, 0, 0, 0, 0, 0, 1, 2 }
    };

    private static readonly int[] SampleRates = { 16000, 32000, 44100, 48000 };

    // A2DP Spec Table 12.24: Proto_8_80 prototype filter coefficients (scaled by -8 for synthesis)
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

    private static readonly double[,] SynthCos8 = BuildSynthCos8();
    private static readonly byte[] Crc8Table = BuildCrc8Table();

    private readonly double[][] _v = { new double[160], new double[160] };
    private readonly double[] _u = new double[80];
    private readonly int[,] _scaleFactors = new int[2, MaxSubbands];
    private readonly int[,] _bitneed = new int[2, MaxSubbands];
    private readonly int[,] _bits = new int[2, MaxSubbands];
    private readonly double[,,] _sbSamples = new double[2, MaxBlocks, MaxSubbands];
    private readonly double[] _pcmCh0 = new double[MaxBlocks * MaxSubbands];
    private readonly double[] _pcmCh1 = new double[MaxBlocks * MaxSubbands];
    private readonly byte[] _crcBuf = new byte[12];

    public void Reset()
    {
        Array.Clear(_v[0]);
        Array.Clear(_v[1]);
    }

    /// <summary>
    /// Scans an incoming DS4 Bluetooth audio payload for CRC-8 verified mSBC (0xAD) or SBC (0x9C) frames,
    /// decodes them to mono 16-bit PCM, and returns the total number of samples written to <paramref name="outMonoPcm"/>.
    /// </summary>
    public int DecodePayload(ReadOnlySpan<byte> payload, Span<short> outMonoPcm, out int sampleRate)
    {
        sampleRate = 16000;
        int totalSamples = 0;
        int offset = 0;

        while (offset + 4 < payload.Length && totalSamples + 128 <= outMonoPcm.Length)
        {
            byte sync = payload[offset];
            if (sync == 0xAD || sync == 0x9C)
            {
                if (TryDecodeFrame(payload[offset..], outMonoPcm[totalSamples..], out int consumed, out int samples, out int rate))
                {
                    totalSamples += samples;
                    sampleRate = rate;
                    offset += consumed;
                    continue;
                }
            }
            offset++;
        }

        return totalSamples;
    }

    public bool TryDecodeFrame(ReadOnlySpan<byte> frame, Span<short> outMonoPcm, out int frameBytes, out int samplesDecoded, out int sampleRate)
    {
        frameBytes = 0;
        samplesDecoded = 0;
        sampleRate = 16000;

        if (frame.Length < 12) return false;

        bool isMsbc = frame[0] == 0xAD;
        if (!isMsbc && frame[0] != 0x9C) return false;

        int freqIdx, blocks, chanMode, channels, subbands, bitpool;
        bool loudness, jointStereo;

        if (isMsbc)
        {
            // HFP 1.6 mSBC fixed parameters: 16 kHz, 15 blocks, Mono, Loudness, 8 subbands, bitpool 26 (57 bytes)
            if (frame[1] != 0x00 || frame[2] != 0x00) return false;
            freqIdx = 0;
            blocks = 15;
            chanMode = 0;
            channels = 1;
            loudness = true;
            subbands = 8;
            bitpool = 26;
            jointStereo = false;
            frameBytes = 57;
        }
        else
        {
            byte b1 = frame[1];
            byte b2 = frame[2];
            freqIdx = (b1 >> 6) & 0x03;
            blocks = 4 * (((b1 >> 4) & 0x03) + 1);
            chanMode = (b1 >> 2) & 0x03;
            loudness = (b1 & 0x02) == 0;
            subbands = (b1 & 0x01) != 0 ? 8 : 4;
            bitpool = b2;

            // DS4 Bluetooth audio always uses 8 subbands
            if (subbands != 8 || bitpool < 2 || bitpool > 64) return false;

            channels = chanMode == 0 ? 1 : 2;
            jointStereo = chanMode == 3;

            int bodyBits = chanMode switch
            {
                0 => blocks * bitpool,              // Mono
                1 => blocks * 2 * bitpool,          // Dual Channel
                2 => blocks * bitpool,              // Stereo
                _ => subbands + blocks * bitpool    // Joint Stereo
            };
            frameBytes = 4 + (4 * subbands * channels) / 8 + (bodyBits + 7) / 8;
        }

        if (frameBytes > frame.Length || frameBytes < 12) return false;
        sampleRate = SampleRates[freqIdx];

        // Verify CRC-8 over header bytes 1..2 + optional join byte + scale factors
        int pos = 4;
        int crcLen = 0;
        _crcBuf[crcLen++] = frame[1];
        _crcBuf[crcLen++] = frame[2];

        byte joinByte = 0;
        if (jointStereo)
        {
            joinByte = frame[pos++];
            _crcBuf[crcLen++] = joinByte;
        }

        for (int ch = 0; ch < channels; ch++)
        {
            for (int sb = 0; sb < subbands; sb += 2)
            {
                byte packed = frame[pos++];
                _crcBuf[crcLen++] = packed;
                _scaleFactors[ch, sb] = (packed >> 4) & 0x0F;
                _scaleFactors[ch, sb + 1] = packed & 0x0F;
            }
        }

        byte expectedCrc = ComputeCrc8(_crcBuf, crcLen);
        if (expectedCrc != frame[3])
            return false;

        // Compute bit allocation (Loudness or SNR)
        if (chanMode == 1)
        {
            // Dual channel: independent bitpool per channel
            ComputeBitAllocationSingleChannel(0, freqIdx, loudness, bitpool);
            ComputeBitAllocationSingleChannel(1, freqIdx, loudness, bitpool);
        }
        else
        {
            ComputeBitAllocation(channels, freqIdx, loudness, bitpool);
        }

        // Unpack and dequantize subband samples
        int bitPos = pos * 8;
        int totalBits = frameBytes * 8;
        for (int blk = 0; blk < blocks; blk++)
        {
            for (int ch = 0; ch < channels; ch++)
            {
                for (int sb = 0; sb < subbands; sb++)
                {
                    int b = _bits[ch, sb];
                    if (b <= 0)
                    {
                        _sbSamples[ch, blk, sb] = 0.0;
                        continue;
                    }
                    if (bitPos + b > totalBits) return false;
                    uint raw = ReadBits(frame, ref bitPos, b);
                    double levels = (1 << b) - 1;
                    double scale = 1 << (_scaleFactors[ch, sb] + 1);
                    _sbSamples[ch, blk, sb] = scale * (((raw * 2.0 + 1.0) / levels) - 1.0);
                }
            }

            if (jointStereo)
            {
                for (int sb = 0; sb < subbands - 1; sb++)
                {
                    if ((joinByte & (1 << (7 - sb))) != 0)
                    {
                        double m = _sbSamples[0, blk, sb];
                        double s = _sbSamples[1, blk, sb];
                        _sbSamples[0, blk, sb] = m + s;
                        _sbSamples[1, blk, sb] = m - s;
                    }
                }
            }
        }

        // 8-subband polyphase synthesis filterbank
        samplesDecoded = blocks * subbands;
        if (samplesDecoded > outMonoPcm.Length) return false;

        SynthesizeChannel(0, blocks, _pcmCh0);
        if (channels == 2)
        {
            SynthesizeChannel(1, blocks, _pcmCh1);
            for (int i = 0; i < samplesDecoded; i++)
            {
                double mix = (_pcmCh0[i] + _pcmCh1[i]) * 0.5;
                outMonoPcm[i] = (short)Math.Clamp(Math.Round(mix), -32768.0, 32767.0);
            }
        }
        else
        {
            for (int i = 0; i < samplesDecoded; i++)
            {
                outMonoPcm[i] = (short)Math.Clamp(Math.Round(_pcmCh0[i]), -32768.0, 32767.0);
            }
        }

        return true;
    }

    private void SynthesizeChannel(int ch, int blocks, double[] dst)
    {
        double[] v = _v[ch];
        for (int blk = 0; blk < blocks; blk++)
        {
            // Shift V[0..143] -> V[16..159]
            Array.Copy(v, 0, v, 16, 144);

            // Matrixing: V[i] = sum_{k=0..7} cos((i+4)*(k+0.5)*pi/8) * sb[k]
            for (int i = 0; i < 16; i++)
            {
                double sum = 0.0;
                for (int k = 0; k < 8; k++)
                    sum += SynthCos8[i, k] * _sbSamples[ch, blk, k];
                v[i] = sum;
            }

            // Build U[80] from V[160]
            for (int i = 0; i < 5; i++)
            {
                int uBase = i * 16;
                int vBase = i * 32;
                for (int j = 0; j < 8; j++)
                {
                    _u[uBase + j] = v[vBase + j];
                    _u[uBase + 8 + j] = v[vBase + 24 + j];
                }
            }

            // Window by -8 * Proto8 and accumulate 8 output PCM samples
            int outBase = blk * 8;
            for (int j = 0; j < 8; j++)
            {
                double acc = 0.0;
                for (int i = 0; i < 10; i++)
                {
                    int idx = i * 8 + j;
                    acc += _u[idx] * Proto8[idx] * -8.0;
                }
                dst[outBase + j] = acc;
            }
        }
    }

    private void ComputeBitAllocation(int channels, int freqIdx, bool loudness, int bitpool)
    {
        int maxBitneed = 0;
        for (int ch = 0; ch < channels; ch++)
        {
            for (int sb = 0; sb < MaxSubbands; sb++)
            {
                int bn = ComputeBitneed(ch, sb, freqIdx, loudness);
                _bitneed[ch, sb] = bn;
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
                for (int sb = 0; sb < MaxSubbands; sb++)
                {
                    int bn = _bitneed[ch, sb];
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
            for (int sb = 0; sb < MaxSubbands; sb++)
            {
                int bn = _bitneed[ch, sb];
                if (bn < bitslice + 2)
                    _bits[ch, sb] = 0;
                else
                    _bits[ch, sb] = Math.Min(bn - bitslice, 16);
            }
        }

        int sbIdx = 0;
        while (bitcount < bitpool && sbIdx < MaxSubbands)
        {
            for (int ch = 0; ch < channels && bitcount < bitpool; ch++)
            {
                if (_bits[ch, sbIdx] >= 2 && _bits[ch, sbIdx] < 16)
                {
                    _bits[ch, sbIdx]++;
                    bitcount++;
                }
                else if (_bitneed[ch, sbIdx] == bitslice + 1 && bitpool > bitcount + 1)
                {
                    _bits[ch, sbIdx] = 2;
                    bitcount += 2;
                }
            }
            sbIdx++;
        }

        sbIdx = 0;
        while (bitcount < bitpool && sbIdx < MaxSubbands)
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

    private void ComputeBitAllocationSingleChannel(int ch, int freqIdx, bool loudness, int bitpool)
    {
        int maxBitneed = 0;
        for (int sb = 0; sb < MaxSubbands; sb++)
        {
            int bn = ComputeBitneed(ch, sb, freqIdx, loudness);
            _bitneed[ch, sb] = bn;
            if (bn > maxBitneed) maxBitneed = bn;
        }

        int bitcount = 0;
        int slicecount = 0;
        int bitslice = maxBitneed + 1;

        do
        {
            bitslice--;
            bitcount += slicecount;
            slicecount = 0;
            for (int sb = 0; sb < MaxSubbands; sb++)
            {
                int bn = _bitneed[ch, sb];
                if (bn > bitslice + 1 && bn < bitslice + 16)
                    slicecount++;
                else if (bn == bitslice + 1)
                    slicecount += 2;
            }
        }
        while (bitcount + slicecount < bitpool);

        if (bitcount + slicecount == bitpool)
        {
            bitcount += slicecount;
            bitslice--;
        }

        for (int sb = 0; sb < MaxSubbands; sb++)
        {
            int bn = _bitneed[ch, sb];
            _bits[ch, sb] = bn < bitslice + 2 ? 0 : Math.Min(bn - bitslice, 16);
        }

        int sbIdx = 0;
        while (bitcount < bitpool && sbIdx < MaxSubbands)
        {
            if (_bits[ch, sbIdx] >= 2 && _bits[ch, sbIdx] < 16)
            {
                _bits[ch, sbIdx]++;
                bitcount++;
            }
            else if (_bitneed[ch, sbIdx] == bitslice + 1 && bitpool > bitcount + 1)
            {
                _bits[ch, sbIdx] = 2;
                bitcount += 2;
            }
            sbIdx++;
        }

        sbIdx = 0;
        while (bitcount < bitpool && sbIdx < MaxSubbands)
        {
            if (_bits[ch, sbIdx] < 16)
            {
                _bits[ch, sbIdx]++;
                bitcount++;
            }
            sbIdx++;
        }
    }

    private int ComputeBitneed(int ch, int sb, int freqIdx, bool loudness)
    {
        int sf = _scaleFactors[ch, sb];
        if (!loudness) return sf;
        if (sf == 0) return -5;
        int l = sf - Offset8[freqIdx, sb];
        return l > 0 ? l / 2 : l;
    }

    private static uint ReadBits(ReadOnlySpan<byte> buf, ref int bitPos, int bitCount)
    {
        uint val = 0;
        for (int i = 0; i < bitCount; i++)
        {
            val = (val << 1) | (uint)((buf[bitPos >> 3] >> (7 - (bitPos & 7))) & 1);
            bitPos++;
        }
        return val;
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

    private static double[,] BuildSynthCos8()
    {
        var m = new double[16, 8];
        for (int i = 0; i < 16; i++)
        {
            for (int k = 0; k < 8; k++)
            {
                m[i, k] = Math.Cos((i + 4.0) * (k + 0.5) * Math.PI / 8.0);
            }
        }
        return m;
    }
}
