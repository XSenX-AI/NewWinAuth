using System.Buffers.Binary;
using System.Security.Cryptography;

namespace NewAuth;

internal static class TotpCalculator
{
    public static string Calculate(ReadOnlySpan<byte> secretKey, long counter, int digits)
    {
        if (digits is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(digits));
        }

        Span<byte> counterBytes = stackalloc byte[sizeof(long)];
        Span<byte> hash = stackalloc byte[SHA1.HashSizeInBytes];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);
        HMACSHA1.HashData(secretKey, counterBytes, hash);

        int offset = hash[^1] & 0x0f;
        uint binaryCode = BinaryPrimitives.ReadUInt32BigEndian(hash.Slice(offset, sizeof(uint))) & 0x7fffffff;
        uint modulus = 1;
        for (int index = 0; index < digits; index++)
        {
            modulus *= 10;
        }

        return (binaryCode % modulus).ToString($"D{digits}");
    }
}
