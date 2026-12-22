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
using Jube.App.Code;
using Jube.Test.Audit.Ingestion.Support;
using Newtonsoft.Json;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Code
{
    [Trait("Category", "Unit")]
    public sealed class FiniteDoubleNewtonsoftConverterAuditTests
    {
        private static FiniteDoubleTarget Read(string json)
        {
            return JsonConvert.DeserializeObject<FiniteDoubleTarget>(json, new FiniteDoubleNewtonsoftConverter())!;
        }

        [Fact]
        public void NumbersAndNumericStringsAreReadAndANullableMayBeNull()
        {
            var first = Read("""{"A":1,"B":2.5}""");
            var second = Read("""{"A":"3.5","B":null}""");

            (first.A, first.B).Should().Be((1.0, 2.5));
            (second.A, second.B).Should().Be((3.5, null));
        }

        [Fact]
        public void ANullForANonNullableDoubleIsRefusedAsNotFinite()
        {
            var act = () => Read("""{"A":null}""");

            act.Should().Throw<JsonSerializationException>().WithMessage("The value must be a finite number.*");
        }

        [Theory]
        [InlineData("""{"A":"abc"}""")]
        [InlineData("""{"A":true}""")]
        [InlineData("""{"A":"1,5"}""")]
        public void ATokenThatIsNotANumberIsRefusedWithTheDocumentedMessage(string json)
        {
            var act = () => Read(json);

            act.Should().Throw<JsonSerializationException>().WithMessage("The value could not be read as a number.*");
        }

        [Theory]
        [InlineData("""{"A":"NaN"}""")]
        [InlineData("""{"A":NaN}""")]
        [InlineData("""{"A":"Infinity"}""")]
        public void ANonFiniteValueIsRefusedWithTheDocumentedMessage(string json)
        {
            var act = () => Read(json);

            act.Should().Throw<JsonSerializationException>().WithMessage("The value must be a finite number.*");
        }

        [Fact]
        public void ADoubleIsWrittenAsANumberAndANullableNullAsNull()
        {
            JsonConvert.SerializeObject(new FiniteDoubleTarget { A = 1.5, B = null },
                    new FiniteDoubleNewtonsoftConverter())
                .Should().Be("""{"A":1.5,"B":null}""");
        }

        [Fact]
        public void OnlyDoubleAndNullableDoubleAreConvertible()
        {
            var converter = new FiniteDoubleNewtonsoftConverter();

            converter.CanConvert(typeof(double)).Should().BeTrue();
            converter.CanConvert(typeof(double?)).Should().BeTrue();
            converter.CanConvert(typeof(float)).Should().BeFalse();
            converter.CanConvert(typeof(decimal)).Should().BeFalse();
        }
    }
}