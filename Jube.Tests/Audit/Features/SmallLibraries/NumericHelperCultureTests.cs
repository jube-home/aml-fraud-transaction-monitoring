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
    public sealed class NumericHelperCultureTests
    {
        private static void UnderCulture(string name, Action body)
        {
            var original = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(name);
                body();
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Theory]
        [InlineData("de-DE")]
        [InlineData("fr-FR")]
        [InlineData("en-GB")]
        public void ValReadsADotAsTheDecimalSeparatorWhateverTheServerCulture(string culture)
        {
            UnderCulture(culture, () =>
            {
                NumericHelper.Val("1.5").Should().Be(1.5);
                NumericHelper.Val("2.25abc").Should().Be(2.25);
                NumericHelper.Val((object)"1.5").Should().Be(1.5);
                NumericHelper.Val(1.5).Should().Be(1.5);
            });
        }

        [Theory]
        [InlineData("de-DE")]
        [InlineData("fr-FR")]
        public void IsNumericJudgesABoxedDoubleAndADotDecimalStringTheSameWhateverTheServerCulture(string culture)
        {
            UnderCulture(culture, () =>
            {
                NumericHelper.IsNumeric(1.5).Should().BeTrue();
                NumericHelper.IsNumeric("1.5").Should().BeTrue();
                NumericHelper.IsNumeric("abc").Should().BeFalse();
            });
        }
    }
}
