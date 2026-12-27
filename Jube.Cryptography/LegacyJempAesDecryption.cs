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

    public class LegacyJempAesDecryption
    {
        private const int Iterations = 100_000;
        private const int KeyLength = 32;
        private const int IvLength = 16;
        private const int HmacLength = 32;

        private readonly bool fixedInitialisationVectorEnabled;
        private readonly byte[] key;
        private readonly byte[] fixedInitialisationVector;
        private readonly byte[] salt;

        public LegacyJempAesDecryption(string password, string? salt, bool fixedInitialisationVectorEnabled = true)
            : this(DeriveKeyMaterial(password, salt), salt, fixedInitialisationVectorEnabled)
        {
        }

        public LegacyJempAesDecryption(byte[] keyMaterial, string? salt, bool fixedInitialisationVectorEnabled = true)
        {
            if (keyMaterial.Length != KeyLength + IvLength)
            {
                throw new InvalidDecryptionException("Not a supported Jube export package.");
            }

            this.salt = Encoding.UTF8.GetBytes(salt ?? "");
            this.fixedInitialisationVectorEnabled = fixedInitialisationVectorEnabled;
            key = keyMaterial[..KeyLength];
            fixedInitialisationVector = keyMaterial[KeyLength..];
        }

        public static byte[] DeriveKeyMaterial(string password, string? salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(password, Encoding.UTF8.GetBytes(salt ?? ""), Iterations,
                HashAlgorithmName.SHA256, KeyLength + IvLength);
        }

        public byte[] Decrypt(byte[] encryptedData)
        {
            try
            {
                return DecryptWithRandomInitialisationVector(encryptedData);
            }
            catch (Exception) when (fixedInitialisationVectorEnabled)
            {
                return DecryptWithFixedInitialisationVector(encryptedData);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                throw new InvalidDecryptionException(ex.Message);
            }
        }

        private byte[] DecryptWithRandomInitialisationVector(byte[] encryptedData)
        {
            var hmac = encryptedData[..HmacLength];
            var iv = encryptedData[HmacLength..(HmacLength + IvLength)];
            var cipherText = encryptedData[(HmacLength + IvLength)..];

            var decrypted = DecryptCbc(cipherText, iv);

            return CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, decrypted), hmac)
                ? decrypted
                : throw new InvalidDecryptionException("The package failed its integrity check.");
        }

        private byte[] DecryptWithFixedInitialisationVector(byte[] encryptedData)
        {
            try
            {
                var hmac = encryptedData[..HmacLength];
                var cipherText = encryptedData[HmacLength..];

                var decrypted = DecryptCbc(cipherText, fixedInitialisationVector);

                return CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(salt, decrypted), hmac)
                    ? decrypted
                    : throw new InvalidDecryptionException("The package failed its integrity check.");
            }
            catch (InvalidDecryptionException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                throw new InvalidDecryptionException(ex.Message);
            }
        }

        private byte[] DecryptCbc(byte[] cipherText, byte[] iv)
        {
            using var aes = Aes.Create();
            aes.Key = key;

            return aes.DecryptCbc(cipherText, iv);
        }
    }
}