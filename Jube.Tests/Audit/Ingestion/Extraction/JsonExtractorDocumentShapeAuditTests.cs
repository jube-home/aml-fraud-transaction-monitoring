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

using System.Text;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Newtonsoft.Json;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorDocumentShapeAuditTests
    {
        [Theory]
        [InlineData("""{"TxnId":"T-1"} trailing""", "T-1")]
        [InlineData("""{"TxnId":"T-1"}{"TxnId":"T-2"}""", "T-1")]
        [InlineData("""{"TxnId":"a","TxnId":"b"}""", "b")]
        public void OnlyTheFirstObjectIsReadAndAnythingAfterItIsIgnoredAndADuplicatedKeyTakesTheLastValue(
            string body, string expected)
        {
            var context = JsonExtraction.Extract(JsonExtraction.NewModel(), body);

            context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be(expected);
        }

        [Theory]
        [InlineData("""[{"TxnId":"T-1"}]""")]
        [InlineData("\"text\"")]
        [InlineData("42")]
        [InlineData("{\"TxnId\":\"T-1\"")]
        public void ADocumentThatIsNotOneCompleteObjectIsRefusedWithAJsonException(string body)
        {
            var act = () => JsonExtraction.Extract(JsonExtraction.NewModel(), body);

            act.Should().Throw<JsonException>();
        }

        [Fact]
        public void AnObjectNestedSixtyFiveLevelsDeepIsRefusedWithAJsonException()
        {
            var builder = new StringBuilder("{\"TxnId\":\"T-1\",\"a\":");

            for (var i = 0; i < 64; i++)
            {
                builder.Append("{\"a\":");
            }

            builder.Append('1');
            builder.Append('}', 65);

            var act = () => JsonExtraction.Extract(JsonExtraction.NewModel(), builder.ToString());

            act.Should().Throw<JsonException>();
        }
    }
}
