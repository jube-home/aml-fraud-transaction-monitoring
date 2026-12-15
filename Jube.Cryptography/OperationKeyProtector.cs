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

namespace Jube.Cryptography
{
    using System.Security.Cryptography;
    using System.Text;
    using Exceptions;

    public static class OperationKeyProtector
    {
        private const int NonceBytes = 12;
        private const int TagBytes = 16;
        private static readonly byte[] info = [.. "jube-preservation-operation-key-v1"u8];

        public static string Protect(byte[] key, string? serverSecret, Guid operationGuid)
        {
            var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
            var cipher = new byte[key.Length];
            var tag = new byte[TagBytes];

            using var aes = new AesGcm(DeriveWrappingKey(serverSecret), TagBytes);
            aes.Encrypt(nonce, key, cipher, tag, operationGuid.ToByteArray());

            return Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
        }

        public static byte[] Unprotect(string protectedKey, string? serverSecret, Guid operationGuid)
        {
            var wrappingKey = DeriveWrappingKey(serverSecret);

            try
            {
                var bytes = Convert.FromBase64String(protectedKey);

                if (bytes.Length <= NonceBytes + TagBytes)
                {
                    throw new InvalidDecryptionException("The protected key is too short.");
                }

                var plain = new byte[bytes.Length - NonceBytes - TagBytes];

                using var aes = new AesGcm(wrappingKey, TagBytes);
                aes.Decrypt(bytes.AsSpan(0, NonceBytes), bytes.AsSpan(NonceBytes + TagBytes),
                    bytes.AsSpan(NonceBytes, TagBytes), plain, operationGuid.ToByteArray());

                return plain;
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException)
            {
                throw new InvalidDecryptionException("The protected key could not be opened.");
            }
        }

        private static byte[] DeriveWrappingKey(string? serverSecret)
        {
            return string.IsNullOrWhiteSpace(serverSecret)
                ? throw new InvalidOperationException("No server secret is set to protect an operation key.")
                : HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(serverSecret), 32, null, info);
        }
    }
}