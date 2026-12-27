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
    using System.Buffers.Binary;
    using System.Security.Cryptography;
    using System.Text;
    using Exceptions;

    public class JempAesEncryption(
        string password,
        string? legacySalt = null,
        bool legacyFixedInitialisationVectorEnabled = true)
    {
        public const int MinimumPasswordLength = 12;

        private const byte FormatVersion = 3;
        private const int Iterations = 600_000;
        private const int MinimumIterations = 100_000;
        private const int MaximumIterations = 1_000_000;
        private const int SaltLength = 16;
        private const int NonceLength = 12;
        private const int TagLength = 16;
        private const int KeyLength = 32;
        private const int MagicLength = 4;
        private const int IterationsOffset = MagicLength + 1;
        private const int SaltOffset = IterationsOffset + 4;
        private const int NonceOffset = SaltOffset + SaltLength;
        public const int HeaderLength = NonceOffset + NonceLength;

        private static readonly byte[] magic = [.. "JEMP"u8];

        public static bool IsAcceptablePassword(string? candidate)
        {
            return candidate is { Length: >= MinimumPasswordLength };
        }

        public static byte[] CreateHeader()
        {
            var header = new byte[HeaderLength];

            magic.CopyTo(header, 0);
            header[MagicLength] = FormatVersion;
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(IterationsOffset, 4), Iterations);
            RandomNumberGenerator.Fill(header.AsSpan(SaltOffset, SaltLength));
            RandomNumberGenerator.Fill(header.AsSpan(NonceOffset, NonceLength));

            return header;
        }

        public static byte[] DeriveKey(string password, ReadOnlySpan<byte> header)
        {
            if (!HasCurrentHeader(header) || !HasSupportedIterations(header))
            {
                throw new InvalidDecryptionException("Not a supported Jube export package.");
            }

            return Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), header.Slice(SaltOffset, SaltLength),
                BinaryPrimitives.ReadInt32BigEndian(header.Slice(IterationsOffset, 4)), HashAlgorithmName.SHA256,
                KeyLength);
        }

        public static bool IsCurrentFormat(ReadOnlySpan<byte> encryptedData)
        {
            return encryptedData.Length >= HeaderLength + TagLength && HasCurrentHeader(encryptedData);
        }

        public static byte[] EncryptWithKey(byte[] data, byte[] key, byte[] header)
        {
            try
            {
                var result = new byte[HeaderLength + data.Length + TagLength];

                header.AsSpan(0, HeaderLength).CopyTo(result);

                using var gcm = new AesGcm(key, TagLength);
                gcm.Encrypt(header.AsSpan(NonceOffset, NonceLength), data, result.AsSpan(HeaderLength, data.Length),
                    result.AsSpan(HeaderLength + data.Length, TagLength), header.AsSpan(0, HeaderLength));

                return result;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                throw new InvalidEncryptionException(ex.Message);
            }
        }

        public static byte[] DecryptWithKey(byte[] encryptedData, byte[] key, string? legacySalt = null,
            bool legacyFixedInitialisationVectorEnabled = true)
        {
            try
            {
                if (!IsCurrentFormat(encryptedData))
                {
                    return new LegacyJempAesDecryption(key, legacySalt, legacyFixedInitialisationVectorEnabled)
                        .Decrypt(encryptedData);
                }

                var plainText = new byte[encryptedData.Length - HeaderLength - TagLength];

                Open(encryptedData, key, plainText);

                return plainText;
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

        public static ReadOnlyMemory<byte> DecryptInPlaceWithKey(byte[] encryptedData, byte[] key,
            string? legacySalt = null, bool legacyFixedInitialisationVectorEnabled = true)
        {
            try
            {
                if (!IsCurrentFormat(encryptedData))
                {
                    return new LegacyJempAesDecryption(key, legacySalt, legacyFixedInitialisationVectorEnabled)
                        .Decrypt(encryptedData);
                }

                var length = encryptedData.Length - HeaderLength - TagLength;

                Open(encryptedData, key, encryptedData.AsSpan(HeaderLength, length));

                return encryptedData.AsMemory(HeaderLength, length);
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

        public byte[] Encrypt(byte[] data)
        {
            if (!IsAcceptablePassword(password))
            {
                throw new InvalidPasswordException(MinimumPasswordLength);
            }

            byte[] header;
            byte[] key;

            try
            {
                header = CreateHeader();
                key = DeriveKey(password, header);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                throw new InvalidEncryptionException(ex.Message);
            }

            return EncryptWithKey(data, key, header);
        }

        public byte[] Decrypt(byte[] encryptedData)
        {
            try
            {
                if (!IsCurrentFormat(encryptedData))
                {
                    return new LegacyJempAesDecryption(password, legacySalt, legacyFixedInitialisationVectorEnabled)
                        .Decrypt(encryptedData);
                }

                return DecryptWithKey(encryptedData, DeriveKey(password, encryptedData.AsSpan(0, HeaderLength)));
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

        private static void Open(byte[] encryptedData, byte[] key, Span<byte> plainText)
        {
            if (!HasSupportedIterations(encryptedData))
            {
                throw new InvalidDecryptionException("Not a supported Jube export package.");
            }

            using var gcm = new AesGcm(key, TagLength);
            gcm.Decrypt(encryptedData.AsSpan(NonceOffset, NonceLength),
                encryptedData.AsSpan(HeaderLength, encryptedData.Length - HeaderLength - TagLength),
                encryptedData.AsSpan(encryptedData.Length - TagLength, TagLength), plainText,
                encryptedData.AsSpan(0, HeaderLength));
        }

        private static bool HasCurrentHeader(ReadOnlySpan<byte> data)
        {
            return data.Length >= HeaderLength
                   && data[..MagicLength].SequenceEqual(magic)
                   && data[MagicLength] == FormatVersion;
        }

        private static bool HasSupportedIterations(ReadOnlySpan<byte> header)
        {
            return BinaryPrimitives.ReadInt32BigEndian(header.Slice(IterationsOffset, 4))
                is >= MinimumIterations and <= MaximumIterations;
        }
    }
}