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
using System.Text;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorEncodingAuditTests
    {
        private const string Document =
            "{\"TxnId\":\"T-é中\",\"TxnDateTime\":\"2024-06-15T12:00:00Z\",\"Amount\":12.5}";

        public static TheoryData<string, byte[]> Encodings => new()
        {
            { "utf8", new UTF8Encoding(false).GetBytes(Document) },
            { "utf8 with byte order mark", [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(Document)] },
            {
                "utf16 little endian",
                [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(Document)]
            }
        };

        [Theory]
        [MemberData(nameof(Encodings))]
        public void TheSameDocumentIsReadIntactWhateverItsEncodingOrByteOrderMark(string encoding, byte[] body)
        {
            var model = JsonExtraction.NewModel(JsonExtraction.XPath("Amount", "$.Amount", 3));

            var context = JsonExtraction.Extract(model, body);

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.EntityInstanceEntryId.Should().Be("T-é中", encoding);
            payload.ReferenceDate.Should().Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc), encoding);
            payload.Payload["Amount"].AsDouble().Should().Be(12.5, encoding);
        }
    }
}
