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
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class RequestFieldExtractionConvertAuditTests
    {
        private static readonly DateTime utcNow = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static (bool Result, object Converted) Convert(int dataTypeId, string value)
        {
            var previous = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                var result = RequestFieldExtraction.TryConvert(dataTypeId, value, false, null, false, utcNow,
                    out var converted);

                return (result, converted);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Theory]
        [InlineData("42", true, 42)]
        [InlineData(" 42 ", true, 42)]
        [InlineData("-7", true, -7)]
        [InlineData("42.0", false, null)]
        [InlineData("2147483648", false, null)]
        [InlineData("", false, null)]
        [InlineData("4e2", false, null)]
        public void AnIntegerFieldAcceptsOnlyAWholeNumberThatFitsAnInt(string value, bool expectedResult,
            object expected)
        {
            var (result, converted) = Convert(2, value);

            result.Should().Be(expectedResult);
            converted.Should().Be(expected);
        }

        [Theory]
        [InlineData(3)]
        [InlineData(6)]
        [InlineData(7)]
        public void ADoubleFieldAcceptsDecimalsExponentsAndNaNAndRefusesText(int dataTypeId)
        {
            Convert(dataTypeId, "123.45").Should().Be((true, 123.45));
            Convert(dataTypeId, "1e3").Should().Be((true, 1000.0));
            Convert(dataTypeId, "-0.5").Should().Be((true, -0.5));
            var nan = Convert(dataTypeId, "NaN");
            nan.Result.Should().BeTrue();
            ((double)nan.Converted).Should().Be(double.NaN);
            Convert(dataTypeId, "abc").Should().Be((false, null!));
            Convert(dataTypeId, "").Should().Be((false, null!));
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("TRUE", true)]
        [InlineData("1", true)]
        [InlineData("0", false)]
        [InlineData("false", false)]
        [InlineData("yes", false)]
        [InlineData("", false)]
        public void ABooleanFieldIsTrueOnlyForTrueIgnoringCaseOrOneAndNeverFails(string value, bool expected)
        {
            Convert(5, value).Should().Be((true, expected));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(8)]
        [InlineData(99)]
        public void AStringIpOrUnknownTypedFieldKeepsTheTextAsItIs(int dataTypeId)
        {
            Convert(dataTypeId, "x").Should().Be((true, "x"));
        }
    }
}
