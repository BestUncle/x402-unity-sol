using System;
using System.Text;

namespace Sol402.Utilities
{
    /// <summary>
    /// Simple Base58 encoder compatible with Solana public keys and signatures.
    /// </summary>
    internal static class Base58Encoding
    {
        private const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

        public static string Encode(ReadOnlySpan<byte> data)
        {
            if (data.Length == 0)
            {
                return string.Empty;
            }

            var zeros = 0;
            while (zeros < data.Length && data[zeros] == 0)
            {
                zeros++;
            }

            var input = data.ToArray();
            var encoded = new char[data.Length * 2];
            var length = 0;
            var startAt = zeros;

            while (startAt < input.Length)
            {
                var remainder = 0;
                for (var i = startAt; i < input.Length; i++)
                {
                    var digit = input[i] & 0xFF;
                    var temp = remainder * 256 + digit;
                    input[i] = (byte)(temp / 58);
                    remainder = temp % 58;
                }

                encoded[length++] = Alphabet[remainder];

                while (startAt < input.Length && input[startAt] == 0)
                {
                    startAt++;
                }
            }

            var result = new StringBuilder(zeros + length);
            for (var i = 0; i < zeros; i++)
            {
                result.Append('1');
            }

            for (var i = length - 1; i >= 0; i--)
            {
                result.Append(encoded[i]);
            }

            return result.ToString();
        }
    }
}
