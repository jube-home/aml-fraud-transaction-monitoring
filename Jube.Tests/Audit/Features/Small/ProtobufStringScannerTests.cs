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

using System.Linq;
using System.Text;
using FluentAssertions;
using Jube.OpenTelemetryListener;
using Xunit;

namespace Jube.Test.Audit.Features.Small
{
    [Trait("Category", "Unit")]
    public sealed class ProtobufStringScannerTests
    {
        private static byte[] Field(byte key, params byte[] payload)
        {
            return [key, (byte)payload.Length, .. payload];
        }

        private static byte[] Text(string value)
        {
            return Encoding.UTF8.GetBytes(value);
        }

        [Fact]
        public void ALengthDelimitedPrintableFieldIsExtracted()
        {
            ProtobufStringScanner.ExtractStrings(Field(0x0A, Text("hello"))).Should().Equal("hello");
        }

        [Fact]
        public void AStringInsideANestedMessageIsExtractedAndTheBinaryWrapperIsNot()
        {
            var inner = Field(0x12, Text("world"));

            ProtobufStringScanner.ExtractStrings(Field(0x0A, inner)).Should().Equal("world");
        }

        [Fact]
        public void AVarintFieldIsSkippedAndTheFollowingStringIsStillFound()
        {
            byte[] data = [0x08, 0x96, 0x01, .. Field(0x12, Text("abc"))];

            ProtobufStringScanner.ExtractStrings(data).Should().Equal("abc");
        }

        [Fact]
        public void FixedWidthFieldsAreSkippedByTheirWidth()
        {
            byte[] data = [0x09, 1, 2, 3, 4, 5, 6, 7, 8, 0x15, 1, 2, 3, 4, .. Field(0x1A, Text("tail"))];

            ProtobufStringScanner.ExtractStrings(data).Should().Equal("tail");
        }

        [Fact]
        public void AOneCharacterStringAndAStringWithControlCharactersAreIgnored()
        {
            ProtobufStringScanner.ExtractStrings(Field(0x0A, Text("a"))).Should().BeEmpty();
            ProtobufStringScanner.ExtractStrings(Field(0x0A, 0x01, 0x02)).Should().BeEmpty();
        }

        [Fact]
        public void TabsAndNewlinesCountAsPrintable()
        {
            ProtobufStringScanner.ExtractStrings(Field(0x0A, Text("a\tb\n"))).Should().Equal("a\tb\n");
        }

        [Fact]
        public void ALengthRunningPastTheBufferStopsTheScanWithoutThrowing()
        {
            byte[] data = "\n\tabc"u8.ToArray();

            ProtobufStringScanner.ExtractStrings(data).Should().BeEmpty();
        }

        [Fact]
        public void AnOverlongVarintAndAnUnknownWireTypeStopTheScanWithoutThrowing()
        {
            var overlong = Enumerable.Repeat((byte)0xFF, 11).ToArray();

            ProtobufStringScanner.ExtractStrings(overlong).Should().BeEmpty();
            ProtobufStringScanner.ExtractStrings([0x0B, 0x01]).Should().BeEmpty();
        }

        [Fact]
        public void AnEmptyBufferYieldsNothing()
        {
            ProtobufStringScanner.ExtractStrings([]).Should().BeEmpty();
        }

        [Fact]
        public void NoMoreThanTwoHundredStringsAreReturned()
        {
            var data = Enumerable.Range(0, 250).SelectMany(_ => Field(0x0A, Text("ab"))).ToArray();

            ProtobufStringScanner.ExtractStrings(data).Should().HaveCount(200);
        }
    }
}
