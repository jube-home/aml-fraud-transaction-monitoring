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

using System;
using System.Buffers.Binary;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Jube.Cryptography;
using Jube.Cryptography.Exceptions;
using Xunit;

namespace Jube.Test.Cryptography
{
    [Trait("Category", "Unit")]
    public sealed class JempAesEncryptionTests
    {
        private const string Password = "unit-test-password";
        private const int HeaderLength = 37;
        private const int SaltOffset = 9;

        [Fact]
        public void EncryptThenDecryptRoundTripsTheOriginalData()
        {
            var data = "some sensitive payload"u8.ToArray();
            var encryption = new JempAesEncryption(Password);

            encryption.Decrypt(encryption.Encrypt(data)).Should().Equal(data);
        }

        [Fact]
        public void EncryptThenDecryptRoundTripsEmptyData()
        {
            var encryption = new JempAesEncryption(Password);

            encryption.Decrypt(encryption.Encrypt([])).Should().BeEmpty();
        }

        [Fact]
        public void DecryptNeedsOnlyThePasswordFromAnotherInstance()
        {
            var data = "moves between environments"u8.ToArray();
            var encrypted = new JempAesEncryption(Password).Encrypt(data);

            new JempAesEncryption(Password).Decrypt(encrypted).Should().Equal(data);
        }

        [Fact]
        public void EncryptCarriesTheFormatMarkerAndVersionInTheClear()
        {
            var encrypted = new JempAesEncryption(Password).Encrypt([1, 2, 3]);

            Encoding.ASCII.GetString(encrypted, 0, 4).Should().Be("JEMP");
            encrypted[4].Should().Be(3);
            encrypted.Length.Should().Be(HeaderLength + 3 + 16);
        }

        [Fact]
        public void EncryptingTwiceGivesADifferentSaltNonceAndCipherText()
        {
            var data = "same data"u8.ToArray();
            var encryption = new JempAesEncryption(Password);

            var first = encryption.Encrypt(data);
            var second = encryption.Encrypt(data);

            first.Skip(SaltOffset).Take(16).Should().NotEqual(second.Skip(SaltOffset).Take(16));
            first.Should().NotEqual(second);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("short")]
        [InlineData("elevenchars")]
        public void EncryptRefusesAPasswordShorterThanTheMinimum(string? password)
        {
            var act = () => new JempAesEncryption(password!).Encrypt([1]);

            act.Should().Throw<InvalidPasswordException>().Which.MinimumLength.Should()
                .Be(JempAesEncryption.MinimumPasswordLength);
        }

        [Fact]
        public void EncryptAcceptsAPasswordOfExactlyTheMinimumLength()
        {
            var password = new string('p', JempAesEncryption.MinimumPasswordLength);
            var encryption = new JempAesEncryption(password);

            encryption.Decrypt(encryption.Encrypt([9])).Should().Equal(9);
        }

        [Fact]
        public void IsAcceptablePasswordAppliesTheMinimum()
        {
            JempAesEncryption.IsAcceptablePassword(null).Should().BeFalse();
            JempAesEncryption.IsAcceptablePassword("").Should().BeFalse();
            JempAesEncryption.IsAcceptablePassword(new string('a', 11)).Should().BeFalse();
            JempAesEncryption.IsAcceptablePassword(new string('a', 12)).Should().BeTrue();
        }

        [Fact]
        public void EncryptOfNullDataThrowsInvalidEncryptionException()
        {
            var act = () => new JempAesEncryption(Password).Encrypt(null!);

            act.Should().Throw<InvalidEncryptionException>();
        }

        [Fact]
        public void DecryptWithAWrongPasswordThrowsInvalidDecryptionException()
        {
            var encrypted = new JempAesEncryption(Password).Encrypt([1, 2, 3]);

            var act = () => new JempAesEncryption("a-different-password").Decrypt(encrypted);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(8)]
        [InlineData(SaltOffset)]
        [InlineData(25)]
        [InlineData(HeaderLength)]
        [InlineData(HeaderLength + 1)]
        public void DecryptOfAnyTamperedByteThrowsInvalidDecryptionException(int offset)
        {
            var encryption = new JempAesEncryption(Password);
            var encrypted = encryption.Encrypt("tamper evident"u8.ToArray());
            encrypted[offset] ^= 0x01;

            var act = () => encryption.Decrypt(encrypted);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void DecryptOfATamperedTagThrowsInvalidDecryptionException()
        {
            var encryption = new JempAesEncryption(Password);
            var encrypted = encryption.Encrypt([1, 2, 3, 4]);
            encrypted[^1] ^= 0x80;

            var act = () => encryption.Decrypt(encrypted);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void DecryptOfATruncatedPackageThrowsInvalidDecryptionException()
        {
            var encryption = new JempAesEncryption(Password);
            var encrypted = encryption.Encrypt([1, 2, 3, 4]);

            var act = () => encryption.Decrypt(encrypted[..^1]);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void DecryptOfTooShortDataThrowsInvalidDecryptionException()
        {
            var act = () => new JempAesEncryption(Password).Decrypt([1, 2, 3]);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void DecryptOfNullDataThrowsInvalidDecryptionException()
        {
            var act = () => new JempAesEncryption(Password).Decrypt(null!);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void DecryptOfBytesThatAreNeitherTheCurrentNorAnEarlierFormatThrowsInvalidDecryptionException()
        {
            var earlierRelease = new byte[200];
            Random.Shared.NextBytes(earlierRelease);

            var act = () => new JempAesEncryption(Password).Decrypt(earlierRelease);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void DecryptRefusesAnIterationCountOutsideTheSupportedRange()
        {
            var encryption = new JempAesEncryption(Password);
            var encrypted = encryption.Encrypt([1, 2, 3]);
            encrypted[5] = 0x7F;

            var act = () => encryption.Decrypt(encrypted);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData(99_999)]
        [InlineData(1_000_001)]
        public void DecryptRefusesAnIterationCountJustOutsideTheSupportedRangeBeforeDerivingAKey(int iterations)
        {
            var encryption = new JempAesEncryption(Password);
            var encrypted = encryption.Encrypt([1, 2, 3]);
            BinaryPrimitives.WriteInt32BigEndian(encrypted.AsSpan(5, 4), iterations);

            var act = () => encryption.Decrypt(encrypted);

            act.Should().Throw<InvalidDecryptionException>().WithMessage("Not a supported Jube export package.");
        }

        [Fact]
        public void DecryptOfAnIterationCountEditedWithinTheSupportedRangeFailsAuthentication()
        {
            var encryption = new JempAesEncryption(Password);
            var encrypted = encryption.Encrypt([1, 2, 3]);
            BinaryPrimitives.WriteInt32BigEndian(encrypted.AsSpan(5, 4), 100_000);

            var act = () => encryption.Decrypt(encrypted);

            act.Should().Throw<InvalidDecryptionException>();
        }

        private const string MasterSalt = "environment-specific-salt";

        private static byte[] MasterRandomVectorPackage(string password, string salt, byte[] data)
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

        private static byte[] MasterFixedVectorPackage(string password, string salt, byte[] data)
        {
            var derived = Rfc2898DeriveBytes.Pbkdf2(password, Encoding.UTF8.GetBytes(salt), 100_000,
                HashAlgorithmName.SHA256, 48);

            using var aes = Aes.Create();
            aes.Key = derived[..32];

            return
            [
                .. HMACSHA256.HashData(Encoding.UTF8.GetBytes(salt), data),
                .. aes.EncryptCbc(data, derived[32..48])
            ];
        }

        [Fact]
        public void APackageWrittenByMasterWithTheRandomVectorLayoutIsStillReadWithItsSalt()
        {
            var data = "written by master"u8.ToArray();
            var package = MasterRandomVectorPackage("short", MasterSalt, data);

            new JempAesEncryption("short", MasterSalt).Decrypt(package).Should().Equal(data);
        }

        [Fact]
        public void APackageWrittenByMasterWithNoSaltConfiguredIsReadWithAnEmptySalt()
        {
            var data = "written by master with no salt"u8.ToArray();
            var package = MasterRandomVectorPackage("", "", data);

            new JempAesEncryption("").Decrypt(package).Should().Equal(data);
        }

        [Fact]
        public void APackageWrittenByAnEarlierReleaseWithAFixedVectorIsReadWhileTheFallbackIsOn()
        {
            var data = "written before the random vector"u8.ToArray();
            var package = MasterFixedVectorPackage(Password, MasterSalt, data);

            new JempAesEncryption(Password, MasterSalt).Decrypt(package).Should().Equal(data);
        }

        [Fact]
        public void APackageWrittenByAnEarlierReleaseWithAFixedVectorIsRefusedWhileTheFallbackIsOff()
        {
            var package = MasterFixedVectorPackage(Password, MasterSalt, [1, 2, 3]);

            var act = () => new JempAesEncryption(Password, MasterSalt, false).Decrypt(package);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData("a-different-password", MasterSalt)]
        [InlineData(Password, "another-salt")]
        public void APackageWrittenByMasterIsRefusedWithAWrongPasswordOrSalt(string password, string salt)
        {
            var package = MasterRandomVectorPackage(Password, MasterSalt, [1, 2, 3]);

            var act = () => new JempAesEncryption(password, salt).Decrypt(package);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void ATamperedPackageWrittenByMasterIsRefused()
        {
            var package = MasterRandomVectorPackage(Password, MasterSalt, "tamper evident"u8.ToArray());
            package[^1] ^= 0x01;

            var act = () => new JempAesEncryption(Password, MasterSalt).Decrypt(package);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void ThePackageThisReleaseWritesIsNeverReadByTheMasterLayoutPath()
        {
            var data = "current format"u8.ToArray();
            var package = new JempAesEncryption(Password, MasterSalt).Encrypt(data);

            new JempAesEncryption(Password, "another-salt").Decrypt(package).Should().Equal(data);
        }

        [Fact]
        public void APackageSealedWithADerivedKeyOpensWithThePasswordAndTheReverse()
        {
            var data = "one format, two ways in"u8.ToArray();
            var header = JempAesEncryption.CreateHeader();
            var key = JempAesEncryption.DeriveKey(Password, header);

            var sealedWithKey = JempAesEncryption.EncryptWithKey(data, key, header);
            var sealedWithPassword = new JempAesEncryption(Password).Encrypt(data);

            new JempAesEncryption(Password).Decrypt(sealedWithKey).Should().Equal(data);
            JempAesEncryption.DecryptWithKey(sealedWithPassword,
                    JempAesEncryption.DeriveKey(Password, sealedWithPassword.AsSpan(0, HeaderLength)))
                .Should().Equal(data);
            sealedWithKey.Take(HeaderLength).Should().Equal(header);
            sealedWithKey.Length.Should().Be(HeaderLength + data.Length + 16);
        }

        [Fact]
        public void CreateHeaderCarriesTheMarkerTheVersionAndAFreshSaltAndNonce()
        {
            var first = JempAesEncryption.CreateHeader();
            var second = JempAesEncryption.CreateHeader();

            first.Length.Should().Be(HeaderLength);
            Encoding.ASCII.GetString(first, 0, 4).Should().Be("JEMP");
            first[4].Should().Be(3);
            BinaryPrimitives.ReadInt32BigEndian(first.AsSpan(5, 4)).Should().Be(600_000);
            first.Skip(SaltOffset).Should().NotEqual(second.Skip(SaltOffset));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(4, 9)]
        [InlineData(5, 127)]
        public void DeriveKeyRefusesABadMarkerVersionOrIterationCount(int offset, byte value)
        {
            var header = JempAesEncryption.CreateHeader();
            header[offset] = value;

            var act = () => JempAesEncryption.DeriveKey(Password, header);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void AWrongKeyIsRefused()
        {
            var encrypted = new JempAesEncryption(Password).Encrypt([1, 2, 3]);

            var act = () => JempAesEncryption.DecryptWithKey(encrypted, new byte[32]);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void DecryptingInPlaceGivesTheSameBytesInsideTheSameArray()
        {
            var data = RandomNumberGenerator.GetBytes(70_000);
            var encrypted = new JempAesEncryption(Password).Encrypt(data);
            var key = JempAesEncryption.DeriveKey(Password, encrypted.AsSpan(0, HeaderLength));

            var plain = JempAesEncryption.DecryptInPlaceWithKey(encrypted, key);

            plain.ToArray().Should().Equal(data);
            encrypted.Skip(HeaderLength).Take(data.Length).Should().Equal(data);
        }

        [Fact]
        public void ALegacyPackageOpensWithDerivedKeyMaterialAsItDoesWithThePassword()
        {
            const string salt = "legacy-unit-salt";
            var data = "sealed before the current format"u8.ToArray();
            var material = LegacyJempAesDecryption.DeriveKeyMaterial(Password, salt);
            using var aes = Aes.Create();
            aes.Key = material[..32];
            var iv = RandomNumberGenerator.GetBytes(16);
            byte[] encrypted =
                [.. HMACSHA256.HashData(material[..32], data), .. iv, .. aes.EncryptCbc(data, iv)];

            new JempAesEncryption(Password, salt, false).Decrypt(encrypted).Should().Equal(data);
            JempAesEncryption.DecryptWithKey(encrypted, material, salt, false).Should().Equal(data);
            JempAesEncryption.DecryptInPlaceWithKey(encrypted, material, salt, false).ToArray().Should().Equal(data);
        }
    }
}
