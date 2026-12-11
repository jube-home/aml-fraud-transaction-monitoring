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
using System.Collections.Generic;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Test.Audit.Ingestion.Support;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorAssumeLocalAuditTests
    {
        private static DateTime HostNoon()
        {
            var wallClock = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Unspecified);

            return DateTime.SpecifyKind(wallClock - UtcTimestampStorage.HostTimeZone.GetUtcOffset(wallClock),
                DateTimeKind.Utc);
        }

        [Theory]
        [InlineData("True", true)]
        [InlineData("true", true)]
        [InlineData("TRUE", true)]
        [InlineData("False", false)]
        [InlineData("", true)]
        [InlineData("1", false)]
        public void AnOffsetlessDateIsLocalOnlyWhenTheSettingSaysTrueIgnoringCase(string setting, bool local)
        {
            var model = JsonExtraction.NewModel(JsonExtraction.XPath("When", "$.When", 4));
            var settings = new Dictionary<string, string> { ["AssumeLocalDateInPayloadExtraction"] = setting };

            var context = JsonExtraction.Extract(model,
                """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00","When":"2024-06-15T12:00:00"}""", settings);

            var expected = local
                ? HostNoon()
                : new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);
            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should().Be(expected);
            context.EntityAnalysisModelInstanceEntryPayload.Payload["When"].AsDateTime().Should().Be(expected);
        }

        [Theory]
        [InlineData("True")]
        [InlineData("False")]
        public void ADateCarryingZIsUniversalUnderEverySetting(string setting)
        {
            var model = JsonExtraction.NewModel(JsonExtraction.XPath("When", "$.When", 4));
            var settings = new Dictionary<string, string> { ["AssumeLocalDateInPayloadExtraction"] = setting };

            var context = JsonExtraction.Extract(model,
                """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z","When":"2024-06-15T12:00:00Z"}""", settings);

            var expected = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);
            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should().Be(expected);
            context.EntityAnalysisModelInstanceEntryPayload.Payload["When"].AsDateTime().Should().Be(expected);
        }

        [Fact]
        public void WhenTheSettingIsNotConfiguredTheDefaultIsToAssumeLocal()
        {
            var model = JsonExtraction.NewModel();

            var context = JsonExtraction.Extract(model,
                """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00"}""");

            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should()
                .Be(HostNoon());
        }

        [Fact]
        public void AReferenceDateLocationOfNowIgnoresTheBodyDateAndAnyOtherLocationReadsIt()
        {
            var clockModel = JsonExtraction.NewModel();
            clockModel.References.ReferenceDatePayloadLocationTypeId = 3;
            var bodyModel = JsonExtraction.NewModel();
            const string body = """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z"}""";
            var before = DateTime.UtcNow;

            var fromClock = JsonExtraction.Extract(clockModel, body);
            var fromBody = JsonExtraction.Extract(bodyModel, body);

            fromClock.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should()
                .BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
            fromClock.EntityAnalysisModelInstanceEntryPayload.Payload["TxnDateTime"].AsDateTime().Should()
                .BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
            fromBody.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should()
                .Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
        }
    }
}
