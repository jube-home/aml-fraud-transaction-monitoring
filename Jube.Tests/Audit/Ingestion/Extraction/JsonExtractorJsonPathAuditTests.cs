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
using Jube.Test.Audit.Ingestion.Support;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorJsonPathAuditTests
    {
        private const string Body =
            """{"TxnId":"T-1","items":[{"sku":"a","price":5},{"sku":"b","price":50}],"a b":{"c":"spaced"}}""";

        [Fact]
        public void FullJsonPathFiltersSlicesAndBracketNamesSelectASingleToken()
        {
            var model = JsonExtraction.NewModel(
                JsonExtraction.XPath("Filter", "$.items[?(@.price > 10)].sku", 1),
                JsonExtraction.XPath("Slice", "$.items[-1:].sku", 1),
                JsonExtraction.XPath("Bracket", "$['a b'].c", 1),
                JsonExtraction.XPath("NoDollar", "items[0].sku", 1));

            var payload = JsonExtraction.Extract(model, Body).EntityAnalysisModelInstanceEntryPayload.Payload;

            payload["Filter"].AsString().Should().Be("b");
            payload["Slice"].AsString().Should().Be("b");
            payload["Bracket"].AsString().Should().Be("spaced");
            payload["NoDollar"].AsString().Should().Be("a");
        }

        [Fact]
        public void APathMatchingSeveralTokensIsAbsentWithoutADefaultAndTakesTheDefaultWhenOneIsGiven()
        {
            var withoutDefault = JsonExtraction.NewModel(
                JsonExtraction.XPath("Descendant", "$..price", 1),
                JsonExtraction.XPath("Wildcard", "$.items[*].sku", 1),
                JsonExtraction.XPath("Filter", "$.items[?(@.price > 10)].sku", 1));
            var withDefault = JsonExtraction.NewModel(
                JsonExtraction.XPath("Descendant", "$..price", 1, defaultValue: "D"),
                JsonExtraction.XPath("Wildcard", "$.items[*].sku", 1, defaultValue: "D"));

            var absent = JsonExtraction.Extract(withoutDefault, Body).EntityAnalysisModelInstanceEntryPayload.Payload;
            var defaulted = JsonExtraction.Extract(withDefault, Body).EntityAnalysisModelInstanceEntryPayload.Payload;

            absent.ContainsKey("Descendant").Should().BeFalse();
            absent.ContainsKey("Wildcard").Should().BeFalse();
            absent["Filter"].AsString().Should().Be("b");
            defaulted["Descendant"].AsString().Should().Be("D");
            defaulted["Wildcard"].AsString().Should().Be("D");
        }
    }
}
