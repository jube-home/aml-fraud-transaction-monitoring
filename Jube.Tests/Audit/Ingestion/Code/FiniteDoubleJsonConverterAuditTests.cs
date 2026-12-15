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

using System.Text.Json;
using FluentAssertions;
using Jube.App.Code;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Code
{
    [Trait("Category", "Unit")]
    public sealed class FiniteDoubleJsonConverterAuditTests
    {
        private static readonly JsonSerializerOptions options = new()
            { Converters = { new FiniteDoubleJsonConverter() } };

        [Theory]
        [InlineData("1.5", 1.5)]
        [InlineData("\"1.5\"", 1.5)]
        [InlineData("\"1e3\"", 1000.0)]
        [InlineData("\" 2 \"", 2.0)]
        public void ANumberOrANumericStringIsReadAsAFiniteDouble(string json, double expected)
        {
            JsonSerializer.Deserialize<double>(json, options).Should().Be(expected);
        }

        [Fact]
        public void AStringThatIsNotANumberIsRefusedWithTheDocumentedMessage()
        {
            var act = () => JsonSerializer.Deserialize<double>("\"abc\"", options);

            act.Should().Throw<JsonException>().WithMessage("The value could not be read as a number.*");
        }

        [Theory]
        [InlineData("\"NaN\"")]
        [InlineData("\"Infinity\"")]
        [InlineData("\"-Infinity\"")]
        public void ANonFiniteStringIsRefusedWithTheDocumentedMessage(string json)
        {
            var act = () => JsonSerializer.Deserialize<double>(json, options);

            act.Should().Throw<JsonException>().WithMessage("The value must be a finite number.*");
        }

        [Theory]
        [InlineData("1e999")]
        [InlineData("true")]
        [InlineData("null")]
        public void AnOverflowingNumberABooleanOrANullIsRefusedAsAJsonException(string json)
        {
            var act = () => JsonSerializer.Deserialize<double>(json, options);

            act.Should().Throw<JsonException>();
        }

        [Fact]
        public void ADoubleIsWrittenAsAPlainJsonNumber()
        {
            JsonSerializer.Serialize(1.5, options).Should().Be("1.5");
        }
    }
}