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
using System.IO;
using System.Linq;
using FluentAssertions;
using Svirfd.Feed;
using Xunit;

namespace Jube.Test.Svirfd
{
    [Trait("Category", "Unit")]
    public sealed class SvirfdSnapshotFileTests
    {
        [Fact]
        public void ASnapshotWhoseBlockLengthListIsAFixedExtensionReadsBack()
        {
            RoundTrip(new string('a', 100_000));
        }

        [Fact]
        public void ASnapshotWithIncompressibleBlocksIsWrittenAndReadsBack()
        {
            var random = new Random(1);
            var noise = new string([.. Enumerable.Range(0, 300_000).Select(_ => (char)random.Next(33, 127))]);

            RoundTrip(noise);
        }

        private static void RoundTrip(string attribution)
        {
            using var fixture = File.OpenRead(Path.Combine(SvirfdFixture.Directory, "snapshot-seq10.msgpack"));
            var snapshot = FeedCodec.FromDto(SnapshotReader.Read(fixture));
            using var output = new MemoryStream();
            using var spool = new MemoryStream();

            SnapshotWriter.Write(snapshot, attribution, "licence", output, spool);
            output.Position = 0;
            var read = SnapshotReader.Read(output);

            read.Attribution.Should().Be(attribution);
            read.LastSeq.Should().Be(snapshot.LastSeq);
        }
    }
}