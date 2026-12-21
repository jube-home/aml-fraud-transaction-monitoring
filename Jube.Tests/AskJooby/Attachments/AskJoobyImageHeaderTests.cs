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
using FluentAssertions;
using Jube.Service.AskJoobyConversation;
using Xunit;
using static Jube.Test.AskJooby.Attachments.AskJoobyAttachmentFixtures;

namespace Jube.Test.AskJooby.Attachments
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyImageHeaderTests
    {
        [Fact]
        public void DimensionsAreReadFromEachFormat()
        {
            foreach (var content in new[] { Png(3, 7), Gif(3, 7), Jpeg(3, 7), Webp(3, 7) })
            {
                AskJoobyImageHeader.TryRead(content, out var width, out var height).Should().BeTrue();
                (width, height).Should().Be((3, 7));
            }
        }

        [Fact]
        public void AHugeClaimIsReportedAsClaimed()
        {
            AskJoobyImageHeader.TryRead(Png(60000, 60000), out var width, out var height).Should().BeTrue();

            ((long)width * height).Should().Be(3_600_000_000L);
        }

        [Fact]
        public void EveryTruncationIsRefusedWithoutThrowing()
        {
            foreach (var content in new[] { Png(3, 7), Gif(3, 7), Jpeg(3, 7), Webp(3, 7) })
            {
                for (var length = 0; length < 8; length++)
                {
                    AskJoobyImageHeader.TryRead(content.AsSpan(0, length), out _, out _).Should().BeFalse();
                }

                for (var length = 8; length < content.Length; length++)
                {
                    // ReSharper disable once AccessToModifiedClosure
                    var act = () => AskJoobyImageHeader.TryRead(content.AsSpan(0, length), out _, out _);

                    act.Should().NotThrow();
                }
            }
        }

        [Fact]
        public void AJpegWithNoFrameWithinTheScanBoundIsRefused()
        {
            var content = new byte[2 + 600 * 4];
            content[0] = 0xFF;
            content[1] = 0xD8;

            for (var offset = 2; offset < content.Length; offset += 4)
            {
                content[offset] = 0xFF;
                content[offset + 1] = 0xE1;
                content[offset + 3] = 0x02;
            }

            AskJoobyImageHeader.TryRead(content, out _, out _).Should().BeFalse();
        }

        [Fact]
        public void AJpegSegmentOfZeroLengthIsRefused()
        {
            AskJoobyImageHeader.TryRead([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x00, 0x00, 0x00], out _, out _)
                .Should().BeFalse();
        }

        [Fact]
        public void ZeroAndNegativeDimensionsAreRefused()
        {
            AskJoobyImageHeader.TryRead(Png(0, 4), out _, out _).Should().BeFalse();
            AskJoobyImageHeader.TryRead(Png(-1, 4), out _, out _).Should().BeFalse();
            AskJoobyImageHeader.TryRead(Gif(4, 0), out _, out _).Should().BeFalse();
            AskJoobyImageHeader.TryRead(Jpeg(0, 0), out _, out _).Should().BeFalse();
        }
    }
}