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

namespace Jube.Test.Audit.Platform.Support
{
    public static class MasterPackage
    {
        public const string Salt = "environment-specific-salt";

        public static byte[] Envelope(string password, string salt, byte[] data)
        {
            var derived = Rfc2898DeriveBytes.Pbkdf2(password, Encoding.UTF8.GetBytes(salt), 100_000,
                HashAlgorithmName.SHA256, 48);
            var iv = RandomNumberGenerator.GetBytes(16);

            using var aes = Aes.Create();
            aes.Key = derived[..32];

            return
            [
                .. HMACSHA256.HashData(derived[..32], data), .. iv,
                .. aes.EncryptCbc(data, iv)
            ];
        }
    }
}
