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
using System.Globalization;
using FluentAssertions;
using Jube.Parser;
using Xunit;

namespace Jube.Test.Audit.Features.SmallLibraries
{
    [Trait("Category", "Unit")]
    public sealed class NumericHelperTests
    {
        private static void UnderInvariantCulture(Action body)
        {
            var original = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                body();
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Theory]
        [InlineData("12", true)]
        [InlineData("1.5", true)]
        [InlineData("1e3", true)]
        [InlineData(" 7 ", true)]
        [InlineData("$1,000.50", true)]
        [InlineData("0x1F", true)]
        [InlineData("&H1F", true)]
        [InlineData("0xZZ", false)]
        [InlineData("abc", false)]
        [InlineData("True", true)]
        [InlineData("", false)]
        public void AStringIsNumericWhenItParsesAsANumberAHexLiteralOrABoolean(string text, bool expected)
        {
            UnderInvariantCulture(() => NumericHelper.IsNumeric(text).Should().Be(expected));
        }

        [Fact]
        public void NullAndNonNumericObjectsAreNotNumericWhileABoxedIntegerIs()
        {
            UnderInvariantCulture(() =>
            {
                NumericHelper.IsNumeric(null!).Should().BeFalse();
                NumericHelper.IsNumeric(12).Should().BeTrue();
                NumericHelper.IsNumeric(DateTime.UtcNow).Should().BeFalse();
            });
        }

        [Theory]
        [InlineData("12abc", 12d)]
        [InlineData("abc", 0d)]
        [InlineData(null, 0d)]
        [InlineData("0x10", 16d)]
        [InlineData("&HFF", 255d)]
        [InlineData("1.5.2", 1.5d)]
        public void ValOfAStringReadsTheLongestNumericPrefix(string? text, double expected)
        {
            UnderInvariantCulture(() => NumericHelper.Val(text!).Should().Be(expected));
        }

        [Fact]
        public void ValOfAnObjectFallsBackToBooleanThenToTheDayOfADate()
        {
            UnderInvariantCulture(() =>
            {
                NumericHelper.Val(true).Should().Be(-1);
                NumericHelper.Val((object)"False").Should().Be(0);
                NumericHelper.Val(new DateTime(2026, 1, 17)).Should().Be(17);
                NumericHelper.Val((object)null!).Should().Be(0);
            });
        }

        [Theory]
        [InlineData('7', 7)]
        [InlineData('x', 0)]
        public void ValOfACharacterIsItsDigitOrZero(char value, int expected)
        {
            NumericHelper.Val(value).Should().Be(expected);
        }
    }
}
