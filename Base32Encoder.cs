namespace NewAuth;

internal static class Base32Encoder
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Encode(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty) return string.Empty;

        char[] output = new char[(data.Length * 8 + 4) / 5];
        int buffer = data[0];
        int next = 1;
        int bitsLeft = 8;
        int index = 0;
        while (bitsLeft > 0 || next < data.Length)
        {
            if (bitsLeft < 5)
            {
                if (next < data.Length)
                {
                    buffer = (buffer << 8) | data[next++];
                    bitsLeft += 8;
                }
                else
                {
                    buffer <<= 5 - bitsLeft;
                    bitsLeft = 5;
                }
            }

            output[index++] = Alphabet[(buffer >> (bitsLeft - 5)) & 0x1f];
            bitsLeft -= 5;
        }

        return new string(output, 0, index);
    }

    public static byte[] Decode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        byte[] output = new byte[(value.Length * 5 + 7) / 8];
        int buffer = 0;
        int bits = 0;
        int outputIndex = 0;

        foreach (char character in value)
        {
            if (char.IsWhiteSpace(character) || character == '-') continue;
            if (character == '=') break;

            char upper = char.ToUpperInvariant(character);
            int decoded = upper is >= 'A' and <= 'Z' ? upper - 'A'
                : upper is >= '2' and <= '7' ? upper - '2' + 26
                : -1;
            if (decoded < 0)
            {
                throw new FormatException("Secret Code 不是有效的 Base32 字符串。");
            }

            buffer = (buffer << 5) | decoded;
            bits += 5;
            if (bits >= 8)
            {
                output[outputIndex++] = (byte)(buffer >> (bits - 8));
                bits -= 8;
                buffer &= (1 << bits) - 1;
            }
        }

        if (outputIndex == 0)
        {
            throw new FormatException("Secret Code 不能为空。");
        }
        return output[..outputIndex];
    }
}
