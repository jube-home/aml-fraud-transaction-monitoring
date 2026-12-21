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
using FluentAssertions;
using Jube.Cryptography.Exceptions;
using Jube.Data.Poco;
using Jube.Preservation.Exceptions;
using Jube.Preservation.Models;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class HostilePackageAuditTests
    {
        private static readonly Jube.Preservation.Preservation library = new(null!, "ZzTest");

        private static byte[] Valid()
        {
            return CurrentFormatPackage.Build(CurrentFormatPackage.Wrap());
        }

        private static ImportOptions Options(string password = CurrentFormatPackage.Password)
        {
            return new ImportOptions { Password = password };
        }

        [Fact]
        public void AValidCurrentFormatPackageReadsBackWithItsGuid()
        {
            var wrapper = CurrentFormatPackage.Wrap();

            library.ReadPackage(CurrentFormatPackage.Build(wrapper), Options()).Guid.Should().Be(wrapper.Guid);
        }

        [Fact]
        public void AFlippedCiphertextByteIsRefused()
        {
            var bytes = Valid();
            bytes[^20] ^= 0x01;

            var act = () => library.ReadPackage(bytes, Options());

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void AFlippedSaltByteIsRefused()
        {
            var bytes = Valid();
            bytes[9] ^= 0x01;

            var act = () => library.ReadPackage(bytes, Options());

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData(1)]
        [InlineData(16)]
        [InlineData(0)]
        public void ATruncatedPackageIsRefused(int keep)
        {
            var bytes = Valid();
            var truncated = keep == 1 ? bytes[..^1] : bytes[..keep];

            var act = () => library.ReadPackage(truncated, Options());

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void TheWrongPasswordIsRefused()
        {
            var act = () => library.ReadPackage(Valid(), Options("ZzTestPassword2"));

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData(99_999)]
        [InlineData(1_000_001)]
        public void AnIterationCountOutsideTheAcceptedRangeIsRefused(int iterations)
        {
            var bytes = Valid();
            BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(5, 4), iterations);

            var act = () => library.ReadPackage(bytes, Options());

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void APackageDeclaringMoreThanTheBoundIsRefusedAndOneWithinItIsRead()
        {
            var payload = new Payload
            {
                EntityAnalysisModel = [new EntityAnalysisModel { Name = new string('a', 2_000_000) }]
            };
            var bytes = CurrentFormatPackage.Build(CurrentFormatPackage.Wrap(payload));

            var refused = () => library.ReadPackage(bytes,
                new ImportOptions { Password = CurrentFormatPackage.Password, MaximumDecompressedBytes = 1_999_999 });

            refused.Should().Throw<PackageTooLargeImportException>();

            library.ReadPackage(bytes,
                    new ImportOptions
                        { Password = CurrentFormatPackage.Password, MaximumDecompressedBytes = 2_100_000 })
                .Payload!.EntityAnalysisModel.Should().ContainSingle();
        }
    }
}