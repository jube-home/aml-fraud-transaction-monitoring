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
using System.Collections.Generic;
using FluentAssertions;
using Jube.Service.Repository.Preservation;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class PreservationLimitsTests
    {
        private static PreservationLimits Read(params (string Key, string Value)[] settings)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var (key, value) in settings)
            {
                values[key] = value;
            }

            return PreservationLimits.FromSettings(values.GetValueOrDefault);
        }

        [Fact]
        public void ThePackageCapsDefaultToOneGibibyteAndTheSynchronousAndSnapshotCapsStayAtOneHundredMebibytes()
        {
            var limits = Read();

            limits.MaximumPackageBytes.Should().Be(1_073_741_824);
            limits.MaximumExportBytes.Should().Be(1_073_741_824);
            limits.MaximumDecompressedBytes.Should().Be(1_073_741_824);
            limits.MaximumSynchronousBytes.Should().Be(104_857_600);
            limits.MaximumSnapshotBytes.Should().Be(104_857_600);
            limits.UploadChunkBytes.Should().Be(8_388_608);
            limits.MaximumPackagesHeld.Should().Be(3);
            limits.MaximumOperationsQueued.Should().Be(4);
            limits.PackageRetention.Should().Be(TimeSpan.FromHours(24));
            limits.SynchronousImportBytes.Should().Be(104_857_600);
            limits.SynchronousExportBytes.Should().Be(104_857_600);
            limits.Should().BeEquivalentTo(PreservationLimits.Default, o => o.Excluding(e => e.LegacyPackageSalt));
        }

        [Fact]
        public void EverySettingIsRead()
        {
            var limits = Read(("PreservationImportMaxBytes", "11"), ("PreservationExportMaxBytes", "12"),
                ("PreservationImportMaxDecompressedBytes", "13"), ("PreservationSynchronousMaxBytes", "14"),
                ("PreservationSnapshotMaxBytes", "15"), ("PreservationUploadChunkBytes", "2097152"),
                ("PreservationPackageMaxHeldPerTenant", "16"), ("PreservationOperationMaxQueuedPerTenant", "17"),
                ("PreservationPackageRetentionMinutes", "18"));

            limits.MaximumPackageBytes.Should().Be(11);
            limits.MaximumExportBytes.Should().Be(12);
            limits.MaximumDecompressedBytes.Should().Be(13);
            limits.MaximumSynchronousBytes.Should().Be(14);
            limits.MaximumSnapshotBytes.Should().Be(15);
            limits.UploadChunkBytes.Should().Be(2_097_152);
            limits.MaximumPackagesHeld.Should().Be(16);
            limits.MaximumOperationsQueued.Should().Be(17);
            limits.PackageRetentionMinutes.Should().Be(18);
        }

        [Fact]
        public void AByteCapLargerThanAnArrayIsHeldAtTwoThousandMillion()
        {
            var limits = Read(("PreservationImportMaxBytes", "9000000000"),
                ("PreservationExportMaxBytes", "9000000000"),
                ("PreservationImportMaxDecompressedBytes", "9000000000"));

            limits.MaximumPackageBytes.Should().Be(2_000_000_000);
            limits.MaximumExportBytes.Should().Be(2_000_000_000);
            limits.MaximumDecompressedBytes.Should().Be(2_000_000_000);
        }

        [Theory]
        [InlineData("1", 1_048_576)]
        [InlineData("999999999", 33_554_432)]
        [InlineData("0", 8_388_608)]
        public void ThePieceSizeIsKeptWithinItsBounds(string configured, int expected)
        {
            Read(("PreservationUploadChunkBytes", configured)).UploadChunkBytes.Should().Be(expected);
        }

        [Fact]
        public void TheSynchronousCapsNeverExceedThePackageCapsAndADisabledExportCapStaysDisabled()
        {
            Read(("PreservationImportMaxBytes", "5")).SynchronousImportBytes.Should().Be(5);
            Read(("PreservationExportMaxBytes", "6")).SynchronousExportBytes.Should().Be(6);
            Read(("PreservationExportMaxBytes", "0")).SynchronousExportBytes.Should().Be(0);
        }
    }
}
