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
using Jube.Test.Audit.Ingestion.Support;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorReferenceDateAuditTests
    {
        private static readonly Dictionary<string, string> assumeUniversal = new()
        {
            ["AssumeLocalDateInPayloadExtraction"] = "False"
        };

        public static TheoryData<bool> PathShapes => new() { false, true };

        private static Jube.Engine.EntityAnalysisModelInvoke.Context.Context Extract(bool ineligibleForFastPath,
            string body)
        {
            var model = ineligibleForFastPath
                ? JsonExtraction.NewModel(JsonExtraction.XPath("Other", "$.a['b']", 1))
                : JsonExtraction.NewModel();

            return JsonExtraction.Extract(model, body, assumeUniversal);
        }

        [Theory]
        [MemberData(nameof(PathShapes))]
        public void AnOffsetReferenceDateIsConvertedToUtcAndAddedToThePayload(bool ineligibleForFastPath)
        {
            var context = Extract(ineligibleForFastPath,
                """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00+02:00"}""");

            var expected = new DateTime(2024, 6, 15, 10, 0, 0, DateTimeKind.Utc);
            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should().Be(expected);
            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Kind.Should().Be(DateTimeKind.Utc);
            context.EntityAnalysisModelInstanceEntryPayload.Payload["TxnDateTime"].AsDateTime().Should().Be(expected);
        }

        [Theory]
        [InlineData(false, "1718452800")]
        [InlineData(false, "true")]
        [InlineData(false, "null")]
        [InlineData(false, """{"a":1}""")]
        [InlineData(false, null)]
        [InlineData(true, "1718452800")]
        [InlineData(true, "true")]
        [InlineData(true, "null")]
        [InlineData(true, """{"a":1}""")]
        [InlineData(true, null)]
        public void AReferenceDateThatIsNotAReadableDateStringFallsBackToNowOnBothPaths(bool ineligibleForFastPath,
            string? value)
        {
            var body = value == null ? """{"TxnId":"T-1"}""" : $$"""{"TxnId":"T-1","TxnDateTime":{{value}}}""";
            var before = DateTime.UtcNow;

            var context = Extract(ineligibleForFastPath, body);

            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should()
                .BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
            context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be("T-1");
        }
    }
}
