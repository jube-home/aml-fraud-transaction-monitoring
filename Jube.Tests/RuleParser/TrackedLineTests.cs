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
using Jube.Parser;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class TrackedLineTests
    {
        [Fact]
        public void WithoutAReplacementEveryCharacterMapsToItself()
        {
            var line = new TrackedLine("Return True");

            line.Text.Should().Be("Return True");
            line.ToOriginal(7, 11).Should().Be((7, 11));
        }

        [Fact]
        public void ALongerReplacementMapsBackToTheTextItReplaced()
        {
            var line = new TrackedLine("Return Payload.Amount > 1");
            line.Replace("Payload.Amount", "Data(\"Amount\").AsDouble()");

            line.Text.Should().Be("Return Data(\"Amount\").AsDouble() > 1");
            line.ToOriginal(7, 32).Should().Be((7, 21));
            line.ToOriginal(33, 34).Should().Be((22, 23));
        }

        [Fact]
        public void AShorterReplacementMapsBackToTheTextItReplaced()
        {
            var line = new TrackedLine("Return LongName > 1");
            line.Replace("LongName", "L");

            line.Text.Should().Be("Return L > 1");
            line.ToOriginal(7, 8).Should().Be((7, 15));
            line.ToOriginal(9, 10).Should().Be((16, 17));
        }

        [Fact]
        public void TwoDifferentReplacementsEachMapBack()
        {
            var line = new TrackedLine("A > B");
            line.Replace("A", "Alpha");
            line.Replace("B", "Bravo");

            line.Text.Should().Be("Alpha > Bravo");
            line.ToOriginal(0, 5).Should().Be((0, 1));
            line.ToOriginal(8, 13).Should().Be((4, 5));
        }

        [Fact]
        public void TheSameFindTwiceOnALineIsReplacedBothTimes()
        {
            var line = new TrackedLine("X + X");
            line.Replace("X", "Xray");

            line.Text.Should().Be("Xray + Xray");
            line.ToOriginal(7, 11).Should().Be((4, 5));
        }

        [Fact]
        public void TheLongerOfOverlappingFindsReplacedFirstIsNotReplacedAgainInsideItsLiteral()
        {
            var line = new TrackedLine("Payload.AmountEUR > Payload.Amount");
            line.Replace("Payload.AmountEUR", "Data(\"AmountEUR\").AsDouble()");
            line.Replace("Payload.Amount", "Data(\"Amount\").AsDouble()");

            line.Text.Should().Be("Data(\"AmountEUR\").AsDouble() > Data(\"Amount\").AsDouble()");
            line.ToOriginal(31, 56).Should().Be((20, 34));
        }

        [Fact]
        public void AFindThatIsNotPresentChangesNothing()
        {
            var line = new TrackedLine("Return True");
            line.Replace("Payload.Amount", "x");

            line.Text.Should().Be("Return True");
        }

        [Fact]
        public void AnEmptyLineMapsToZero()
        {
            var line = new TrackedLine(string.Empty);
            line.Replace("x", "y");

            line.ToOriginal(0, 5).Should().Be((0, 0));
        }

        [Fact]
        public void AStartInsideAReplacementMapsToTheWholeReplacedText()
        {
            var line = new TrackedLine("Return Payload.Amount");
            line.Replace("Payload.Amount", "Data(\"Amount\").AsDouble()");

            line.ToOriginal(12, 14).Should().Be((7, 21));
        }

        [Fact]
        public void AStartPastTheEndMapsToTheEndOfTheOriginalLine()
        {
            var line = new TrackedLine("Return True");

            line.ToOriginal(11, 12).Should().Be((11, 11));
            line.ToOriginal(500, 600).Should().Be((11, 11));
        }

        [Fact]
        public void AReferenceInsideALiteralIsLeftAlone()
        {
            var line = new TrackedLine("Return \"see Payload.Amount now\" = Payload.Amount");
            line.Replace("Payload.Amount", "Data(\"Amount\").AsDouble()");

            line.Text.Should().Be("Return \"see Payload.Amount now\" = Data(\"Amount\").AsDouble()");
        }
    }
}
