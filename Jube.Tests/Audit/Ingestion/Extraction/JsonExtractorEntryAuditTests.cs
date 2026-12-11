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
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorEntryAuditTests
    {
        [Theory]
        [InlineData("12345", "12345")]
        [InlineData("1.50", "1.5")]
        [InlineData("true", "True")]
        [InlineData("null", "")]
        [InlineData("absent", "")]
        public void ScalarEntryValuesAreRenderedAsTheirJsonTokenText(string value, string expected)
        {
            var body = value == "absent" ? "{}" : $$"""{"TxnId":{{value}}}""";

            var context = JsonExtraction.Extract(JsonExtraction.NewModel(), body);

            context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be(expected);
            context.EntityAnalysisModelInstanceEntryPayload.Payload["TxnId"].AsString().Should().Be(expected);
        }

        [Theory]
        [InlineData("""{"a":1}""")]
        [InlineData("[1,2]")]
        public void AnObjectOrArrayEntryValueIsRenderedAsItsIndentedJsonText(string value)
        {
            var context = JsonExtraction.Extract(JsonExtraction.NewModel(), $$"""{"TxnId":{{value}}}""");

            var expected = JToken.Parse(value).ToString();
            context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be(expected);
            context.EntityAnalysisModelInstanceEntryPayload.Payload["TxnId"].AsString().Should().Be(expected);
        }
    }
}
