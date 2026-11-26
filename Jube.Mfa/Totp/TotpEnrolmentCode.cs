/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */


using System.Security.Cryptography;
using System.Text;

namespace Jube.Mfa.Totp
{
    public static class TotpEnrolmentCode
    {
        public const int Length = 12;
        public const int GroupLength = 4;

        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string Generate()
        {
            var characters = new char[Length];

            for (var i = 0; i < Length; i++)
            {
                characters[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }

            var builder = new StringBuilder(Length + (Length / GroupLength) - 1);

            for (var i = 0; i < Length; i++)
            {
                if (i > 0 && i % GroupLength == 0)
                {
                    builder.Append('-');
                }

                builder.Append(characters[i]);
            }

            return builder.ToString();
        }

        public static string? Hash(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return null;
            }

            var normalised = new string(code.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

            if (normalised.Length != Length)
            {
                return null;
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalised)));
        }
    }
}
