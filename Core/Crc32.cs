namespace DS4Hub.Core;

public static class Crc32
{
    private static readonly uint[] Table = BuildTable();

    private static uint[] BuildTable()
    {
        var table = new uint[256];
        const uint poly = 0xEDB88320u;
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int j = 0; j < 8; j++)
                c = (c & 1) != 0 ? (poly ^ (c >> 1)) : (c >> 1);
            table[i] = c;
        }
        return table;
    }

    public static uint Compute(byte seedHeader, byte[] data, int offset, int length)
    {
        uint crc = 0xFFFFFFFFu;
        crc = Table[(crc ^ seedHeader) & 0xFF] ^ (crc >> 8);
        for (int i = offset; i < offset + length; i++)
            crc = Table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }
}
