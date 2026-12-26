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
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Workers.Reprocessing
{
    [Trait("Category", "Unit")]
    public sealed class ReplayFieldConverterMasterCastAuditTests
    {
        private static JToken Token(string json)
        {
            using var stringReader = new StringReader(json);
            using var reader = new JsonTextReader(stringReader) { DateParseHandling = DateParseHandling.None };

            return JToken.Load(reader);
        }

        private static InternalValue Convert(string json, int dataTypeId)
        {
            var payload = new DictionaryNoBoxing<string>();

            ReplayFieldConverter.TryAddTyped(payload, "f", Token(json), dataTypeId).Should().BeTrue();

            payload.TryGetValue("f", out var value).Should().BeTrue();

            return value;
        }

        [Theory]
        [InlineData("\"abc\"", "abc")]
        [InlineData("12", "12")]
        [InlineData("true", "true")]
        [InlineData("12.5", "12.5")]
        public void ATextFieldKeepsTheTextOfTheJsonToken(string json, string expected)
        {
            var value = Convert(json, 1);

            value.Type.Should().Be(InternalValue.ValueType.String);
            value.AsString().Should().Be(expected);
        }

        [Theory]
        [InlineData("5", 5)]
        [InlineData("\"5\"", 5)]
        [InlineData("\" 7 \"", 7)]
        [InlineData("-3", -3)]
        public void AnIntegerFieldIsParsedLikeTheMasterIntCast(string json, int expected)
        {
            var value = Convert(json, 2);

            value.Type.Should().Be(InternalValue.ValueType.Int);
            value.AsInt().Should().Be(expected);
        }

        [Theory]
        [InlineData("12.5", 12.5)]
        [InlineData("\"12.5\"", 12.5)]
        [InlineData("7", 7.0)]
        public void ADoubleFieldIsParsedLikeTheMasterFloatCast(string json, double expected)
        {
            var value = Convert(json, 3);

            value.Type.Should().Be(InternalValue.ValueType.Double);
            value.AsDouble().Should().Be(expected);
        }

        [Theory]
        [InlineData("51.5", 6, 51.5)]
        [InlineData("\"-0.12\"", 7, -0.12)]
        public void ALatitudeAndLongitudeAreDoubles(string json, int dataTypeId, double expected)
        {
            var value = Convert(json, dataTypeId);

            value.Type.Should().Be(InternalValue.ValueType.Double);
            value.AsDouble().Should().Be(expected);
        }

        [Theory]
        [InlineData("\"2024-01-02T03:04:05\"")]
        [InlineData("\"2024-01-02 03:04:05\"")]
        public void ADateFieldAcceptsBothSpellingsOfATimestamp(string json)
        {
            var value = Convert(json, 4);

            value.Type.Should().Be(InternalValue.ValueType.DateTime);
            value.AsDateTime().Should().Be(new DateTime(2024, 1, 2, 3, 4, 5));
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("\"true\"", true)]
        [InlineData("\"t\"", true)]
        [InlineData("\"yes\"", true)]
        [InlineData("\"on\"", true)]
        [InlineData("\"1\"", true)]
        [InlineData("false", false)]
        [InlineData("\"false\"", false)]
        [InlineData("\"f\"", false)]
        [InlineData("\"no\"", false)]
        [InlineData("\"off\"", false)]
        [InlineData("\"0\"", false)]
        public void ABooleanFieldAcceptsTheSpellingsPostgresBooleanCastAccepts(string json, bool expected)
        {
            var value = Convert(json, 5);

            value.Type.Should().Be(InternalValue.ValueType.Bool);
            value.AsBool().Should().Be(expected);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        public void ANullTokenIsSkippedAndAddsNoKeyForEveryDataType(int dataTypeId)
        {
            var payload = new DictionaryNoBoxing<string>();

            ReplayFieldConverter.TryAddTyped(payload, "f", JValue.CreateNull(), dataTypeId).Should().BeTrue();

            payload.ContainsKey("f").Should().BeFalse();
        }

        [Theory]
        [InlineData("\"abc\"", 2)]
        [InlineData("\"abc\"", 3)]
        [InlineData("\"not a date\"", 4)]
        [InlineData("\"maybe\"", 5)]
        public void AValueTheMasterCastWouldRejectIsReportedAsFailedAndAddsNothing(string json, int dataTypeId)
        {
            var payload = new DictionaryNoBoxing<string>();

            ReplayFieldConverter.TryAddTyped(payload, "f", Token(json), dataTypeId).Should().BeFalse();

            payload.ContainsKey("f").Should().BeFalse();
        }
    }
}