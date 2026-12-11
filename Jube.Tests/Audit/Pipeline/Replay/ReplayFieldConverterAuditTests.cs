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
using FluentAssertions.Execution;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayFieldConverterAuditTests
    {
        private static (bool Accepted, DictionaryNoBoxing<string> Payload) Convert(string json, int dataTypeId)
        {
            var payload = new DictionaryNoBoxing<string>();
            var accepted = ReplayFieldConverter.TryAddTyped(payload, "F",
                ReplayArchivedTransactionReader.Parse("{\"v\":" + json + "}")["v"], dataTypeId);

            return (accepted, payload);
        }

        [Theory]
        [InlineData("3", true, 3)]
        [InlineData("3.0", true, 3)]
        [InlineData("\"3\"", true, 3)]
        [InlineData("3.5", false, 0)]
        [InlineData("\"x\"", false, 0)]
        [InlineData("4294967296", false, 0)]
        public void AnIntegerFieldAcceptsWholeNumbersAndRefusesFractionsGarbageAndOverflow(string json,
            bool accepted, int expected)
        {
            var (result, payload) = Convert(json, 2);

            using var scope = new AssertionScope();
            result.Should().Be(accepted);

            if (accepted)
            {
                payload["F"].AsInt().Should().Be(expected);
            }
            else
            {
                payload.ContainsKey("F").Should().BeFalse();
            }
        }

        [Theory]
        [InlineData("\"1e2\"", true, 100)]
        [InlineData("2.5", true, 2.5)]
        [InlineData("\"NaN\"", false, 0)]
        [InlineData("\"Infinity\"", false, 0)]
        [InlineData("true", false, 0)]
        public void ADoubleFieldAcceptsFiniteNumbersAndRefusesNaNInfinityAndNonNumbers(string json, bool accepted,
            double expected)
        {
            var (result, payload) = Convert(json, 3);

            using var scope = new AssertionScope();
            result.Should().Be(accepted);

            if (accepted)
            {
                payload["F"].AsDouble().Should().Be(expected);
            }
        }

        [Theory]
        [InlineData("\"2026-01-02T03:04:05Z\"", true)]
        [InlineData("20260102", false)]
        [InlineData("\"not a date\"", false)]
        public void ADateFieldAcceptsAnIsoStringAndRefusesAnIntegerAndGarbage(string json, bool accepted)
        {
            var (result, payload) = Convert(json, 4);

            using var scope = new AssertionScope();
            result.Should().Be(accepted);

            if (accepted)
            {
                payload["F"].AsDateTime().Should().Be(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
            }
        }

        [Theory]
        [InlineData("true", true, true)]
        [InlineData("\"t\"", true, true)]
        [InlineData("\"YES\"", true, true)]
        [InlineData("\"on\"", true, true)]
        [InlineData("1", true, true)]
        [InlineData("\"off\"", true, false)]
        [InlineData("0", true, false)]
        [InlineData("2", false, false)]
        [InlineData("\"maybe\"", false, false)]
        public void ABooleanFieldAcceptsTheListedSpellingsAndRefusesTheRest(string json, bool accepted, bool expected)
        {
            var (result, payload) = Convert(json, 5);

            using var scope = new AssertionScope();
            result.Should().Be(accepted);

            if (accepted)
            {
                payload["F"].AsBool().Should().Be(expected);
            }
        }

        [Fact]
        public void ATextFieldKeepsTheTextOfAnyScalarAndANullIsAcceptedWithoutAddingAnything()
        {
            var number = Convert("5", 1);
            var nothing = Convert("null", 3);

            using var scope = new AssertionScope();
            number.Accepted.Should().BeTrue();
            number.Payload["F"].AsString().Should().Be("5");
            nothing.Accepted.Should().BeTrue();
            nothing.Payload.ContainsKey("F").Should().BeFalse();
        }

        [Fact]
        public void AnIntegerWiderThanSixtyFourBitsIsRefusedAsAFieldThatDoesNotConvert()
        {
            var (result, payload) = Convert("9999999999999999999", 2);

            using var scope = new AssertionScope();
            result.Should().BeFalse();
            payload.ContainsKey("F").Should().BeFalse();
        }
    }
}
