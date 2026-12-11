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

using FluentAssertions;
using Jube.Preservation.Exceptions;
using Jube.Preservation.Models;
using MessagePack;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class PreservationExportBoundTests
    {
        private static byte[] Serialise(int characters)
        {
            return MessagePackSerializer.Serialize(new string('a', characters),
                MessagePackSerializerOptions.Standard.WithCompression(MessagePackCompression.Lz4BlockArray));
        }

        [Fact]
        public void AnExportThatUnpacksToMoreThanAnImportAcceptsIsRefusedAndNamesASwitch()
        {
            var bytes = Serialise(100_000);
            bytes.Length.Should().BeLessThan(10_000);

            var act = () => Jube.Preservation.Preservation.EnsureWithinDecompressedBound(
                new ExportOptions { MaximumDecompressedBytes = 10_000 }, bytes);

            var refusal = act.Should().Throw<ExportRefusedException>().Which;
            refusal.Unpacked.Should().BeTrue();
            refusal.OptionKey.Should().Be("exhaustiveTrainingDetail");
            refusal.EstimatedBytes.Should().BeGreaterThan(100_000);
            refusal.LimitBytes.Should().Be(10_000);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1_000_000)]
        public void AnExportWithinTheBoundOrWithoutOneIsAccepted(long bound)
        {
            var act = () => Jube.Preservation.Preservation.EnsureWithinDecompressedBound(
                new ExportOptions { MaximumDecompressedBytes = bound }, Serialise(100_000));

            act.Should().NotThrow();
        }
    }
}
