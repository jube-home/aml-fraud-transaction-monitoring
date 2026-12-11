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
using System.Linq;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Ingestion.Support;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorNullAndDefaultAuditTests
    {
        private const string AllNull =
            """{"TxnId":"T-1","Name":null,"Amount":null,"Count":null,"Flag":null,"When":null,"Lat":null,"Lon":null,"Ip":null}""";

        private static EntityAnalysisModelRequestXPath[] XPaths(bool withDefaults)
        {
            string? D(string value)
            {
                return withDefaults ? value : null;
            }

            return
            [
                JsonExtraction.XPath("Name", "$.Name", 1, true, D("N")),
                JsonExtraction.XPath("Amount", "$.Amount", 3, true, D("1.5")),
                JsonExtraction.XPath("Count", "$.Count", 2, true, D("3")),
                JsonExtraction.XPath("Flag", "$.Flag", 5, true, D("true")),
                JsonExtraction.XPath("When", "$.When", 4, true, D("7")),
                JsonExtraction.XPath("Lat", "$.Lat", 6, true, D("51.5")),
                JsonExtraction.XPath("Lon", "$.Lon", 7, true, D("-0.12")),
                JsonExtraction.XPath("Ip", "$.Ip", 8, true, D("8.8.8.8"))
            ];
        }

        private static Jube.Engine.EntityAnalysisModelInvoke.Context.Context Extract(bool withDefaults, string body)
        {
            var model = JsonExtraction.NewModel(XPaths(withDefaults));

            return JsonExtraction.Extract(model, body);
        }

        private static void AssertAllNullResult(Jube.Engine.EntityAnalysisModelInvoke.Context.Context context,
            DateTime before)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;
            var keys = context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys;

            payload["Name"].AsString().Should().Be("");
            payload["Ip"].AsString().Should().Be("");
            payload.ContainsKey("Amount").Should().BeFalse();
            payload.ContainsKey("Count").Should().BeFalse();
            payload.ContainsKey("Lat").Should().BeFalse();
            payload.ContainsKey("Lon").Should().BeFalse();
            payload["Flag"].AsBool().Should().BeFalse();
            payload["When"].AsDateTime().Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);

            keys.Select(s => s.Key).Should().BeEquivalentTo("Name", "Ip", "Flag", "When");
            keys.Single(s => s.Key == "Name").KeyValueString.Should().Be("");
            keys.Single(s => s.Key == "Ip").KeyValueString.Should().Be("");
            keys.Single(s => s.Key == "Flag").KeyValueBoolean.Should().Be(0);
        }

        [Fact]
        public void AJsonNullIsTheEmptyStringForTextAndMissingForNumbersWithBooleanFalseAndDateNow()
        {
            var before = DateTime.UtcNow;

            AssertAllNullResult(Extract(false, AllNull), before);
        }

        [Fact]
        public void AMissingMemberTakesItsTypedDefaultAndAPresentNullDoesNot()
        {
            var before = DateTime.UtcNow;

            var missing = Extract(true, """{"TxnId":"T-1"}""");
            var payload = missing.EntityAnalysisModelInstanceEntryPayload.Payload;
            var keys = missing.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys;

            payload["Name"].AsString().Should().Be("N");
            payload["Amount"].AsDouble().Should().Be(1.5);
            payload["Count"].AsInt().Should().Be(3);
            payload["Flag"].AsBool().Should().BeTrue();
            payload["When"].AsDateTime().Should().BeCloseTo(before.AddDays(-7), TimeSpan.FromMinutes(1));
            payload["Lat"].AsDouble().Should().Be(51.5);
            payload["Lon"].AsDouble().Should().Be(-0.12);
            payload["Ip"].AsString().Should().Be("8.8.8.8");
            keys.Single(s => s.Key == "Name").KeyValueString.Should().Be("N");
            keys.Single(s => s.Key == "Amount").KeyValueFloat.Should().Be(1.5);
            keys.Single(s => s.Key == "Count").KeyValueInteger.Should().Be(3);
            keys.Single(s => s.Key == "Flag").KeyValueBoolean.Should().Be(1);
            keys.Single(s => s.Key == "Ip").KeyValueString.Should().Be("8.8.8.8");
            keys.Single(s => s.Key == "When").KeyValueDate.Should().BeCloseTo(before.AddDays(-7), TimeSpan.FromMinutes(1));

            AssertAllNullResult(Extract(true, AllNull), before);
        }
    }
}
