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
using Jube.Service.Repository.PreservationPackage;
using Jube.Service.Repository.PreservationPackage.Models;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class PreservationPackagePlanTests
    {
        [Theory]
        [InlineData(1, 10, 1)]
        [InlineData(10, 10, 1)]
        [InlineData(11, 10, 2)]
        [InlineData(1_073_741_824, 8_388_608, 128)]
        public void ThePieceCountCoversTheWholePackage(long size, int piece, int expected)
        {
            PreservationPackagePlan.ChunkCount(size, piece).Should().Be(expected);
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 10)]
        [InlineData(2, 5)]
        [InlineData(3, 0)]
        [InlineData(-1, 0)]
        public void EveryPieceButTheLastIsFull(int sequence, int expected)
        {
            PreservationPackagePlan.ChunkLength(25, 10, sequence).Should().Be(expected);
        }

        [Theory]
        [InlineData(2, "a", null, 1)]
        [InlineData(1, "a", "a", 2)]
        [InlineData(1, "a", "b", 3)]
        [InlineData(1, "a", null, 3)]
        [InlineData(0, "a", "a", 3)]
        [InlineData(3, "a", "a", 3)]
        [InlineData(-1, "a", "a", 3)]
        public void OnlyTheNextPieceOrAnIdenticalRepeatOfTheLastIsAccepted(int sequence, string hash, string? stored,
            int expected)
        {
            PreservationPackagePlan.Accept(sequence, 2, hash, stored).Should()
                .Be((PreservationChunkAcceptance)expected);
        }

        [Fact]
        public void TheHashIsLowerCaseHexadecimalSha256()
        {
            PreservationPackagePlan.Sha256Of("abc"u8).Should()
                .Be("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
        }

        [Theory]
        [InlineData("../../etc/passwd", "passwd")]
        [InlineData("C:\\temp\\a.jemp", "a.jemp")]
        [InlineData("a\r\nb.jemp", "ab.jemp")]
        [InlineData(null, "")]
        public void TheFileNameIsReducedToItsFinalSegment(string? given, string expected)
        {
            PreservationPackagePlan.FileName(given).Should().Be(expected);
        }

        [Fact]
        public void ALongFileNameIsCut()
        {
            PreservationPackagePlan.FileName(new string('n', 900)).Should().HaveLength(256);
        }
    }
}