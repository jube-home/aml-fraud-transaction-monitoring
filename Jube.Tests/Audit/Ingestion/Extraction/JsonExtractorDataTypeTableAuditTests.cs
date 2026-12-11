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
using System.Globalization;
using System.Linq;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Dto.Options;
using Jube.Test.Audit.Ingestion.Support;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonExtractorDataTypeTableAuditTests
    {
        public static TheoryData<int, string, bool> Rows()
        {
            var rows = new TheoryData<int, string, bool>();

            foreach (var ineligible in new[] { false, true })
            {
                rows.Add(1, "\"abc\"", ineligible);
                rows.Add(2, "42", ineligible);
                rows.Add(3, "12.5", ineligible);
                rows.Add(4, "\"2024-06-15T12:00:00Z\"", ineligible);
                rows.Add(5, "true", ineligible);
                rows.Add(6, "51.5", ineligible);
                rows.Add(7, "-0.12", ineligible);
                rows.Add(8, "\"10.0.0.1\"", ineligible);
                rows.Add(0, "\"x\"", ineligible);
                rows.Add(99, "\"x\"", ineligible);
            }

            return rows;
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void EachDataTypeIsStoredAsItsOwnTypeInThePayloadAndInTheMatchingArchiveKeyColumn(int dataTypeId,
            string json, bool ineligibleForFastPath)
        {
            var previous = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                var paths = ineligibleForFastPath
                    ? new[]
                    {
                        JsonExtraction.XPath("Field", "$.Field", dataTypeId, true),
                        JsonExtraction.XPath("Other", "$.a['b']", 1)
                    }
                    : new[] { JsonExtraction.XPath("Field", "$.Field", dataTypeId, true) };

                var context = JsonExtraction.Extract(JsonExtraction.NewModel(paths),
                    $$"""{"TxnId":"T-1","Field":{{json}}}""");

                var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload["Field"];
                var key = context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Single();

                key.Key.Should().Be("Field");
                key.ProcessingTypeId.Should().Be((byte)ArchiveKeyProcessingType.Payload);

                switch (dataTypeId)
                {
                    case 2:
                        payload.Type.Should().Be(InternalValue.ValueType.Int);
                        payload.AsInt().Should().Be(42);
                        key.KeyValueInteger.Should().Be(42);
                        break;
                    case 3:
                    case 6:
                    case 7:
                        var expected = double.Parse(json, CultureInfo.InvariantCulture);
                        payload.Type.Should().Be(InternalValue.ValueType.Double);
                        payload.AsDouble().Should().Be(expected);
                        key.KeyValueFloat.Should().Be(expected);
                        break;
                    case 4:
                        payload.Type.Should().Be(InternalValue.ValueType.DateTime);
                        payload.AsDateTime().Should().Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
                        payload.AsDateTime().Kind.Should().Be(DateTimeKind.Utc);
                        key.KeyValueDate.Should().Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
                        break;
                    case 5:
                        payload.Type.Should().Be(InternalValue.ValueType.Bool);
                        payload.AsBool().Should().BeTrue();
                        key.KeyValueBoolean.Should().Be(1);
                        break;
                    default:
                        var text = json.Trim('"');
                        payload.Type.Should().Be(InternalValue.ValueType.String);
                        payload.AsString().Should().Be(text);
                        key.KeyValueString.Should().Be(text);
                        break;
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
