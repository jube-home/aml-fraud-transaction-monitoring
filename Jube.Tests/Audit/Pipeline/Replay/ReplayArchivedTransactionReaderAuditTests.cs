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
using Jube.Data.Reporting.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayArchivedTransactionReaderAuditTests
    {
        private static readonly DateTime reference = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        private static readonly DateTime rowCreated = new(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc);

        private static ReplayArchivedTransaction Read(ArchivedTransactionRow row)
        {
            return ReplayArchivedTransactionReader.Read(row, ReplayArchivedTransactionReader.Parse(row.Json));
        }

        private const string Document = """
                                        {"createdDate":"2025-12-31T00:00:00Z","entityAnalysisModelActivationRuleCount":4,
                                         "responseElevation":{"value":9,"content":"c","redirect":"r","foreColor":"f","backColor":"b"},
                                         "activation":{"A":{"visible":true,"forced":false},"B":{"visible":false,"forced":true}},
                                         "shadowActivation":{"S":{"visible":true,"forced":true}},
                                         "abstraction":{"Velocity":4,"Bad":"x"},"ttlCounter":{"T":2.5},"tag":["a",7,"b"],
                                         "prevailingEntityAnalysisModelActivationRuleName":"A",
                                         "payload":{"When":"2026-01-02T03:04:05Z"}}
                                        """;

        [Fact]
        public void TheRowColumnsTakePrecedenceOverTheDocumentForElevationAndActivationCount()
        {
            var row = new ArchivedTransactionRow(Guid.NewGuid(), reference, rowCreated, Document, 6, 11, 2);

            var archived = Read(row);

            using var scope = new AssertionScope();
            archived.ResponseElevation.Value.Should().Be(6);
            archived.ActivationRuleCount.Should().Be(2);
            archived.PrevailingActivationRuleId.Should().Be(11);
            archived.ArchivedDate.Should().Be(rowCreated);
        }

        [Fact]
        public void WithNoRowColumnsTheDocumentSuppliesThemAndTheArchivedDateIsTheRowCreatedDate()
        {
            var archived = Read(new ArchivedTransactionRow(Guid.NewGuid(), reference, rowCreated, Document));

            using var scope = new AssertionScope();
            archived.ResponseElevation.Value.Should().Be(9);
            archived.ResponseElevation.Content.Should().Be("c");
            archived.ResponseElevation.Redirect.Should().Be("r");
            archived.ResponseElevation.ForeColor.Should().Be("f");
            archived.ResponseElevation.BackColor.Should().Be("b");
            archived.ActivationRuleCount.Should().Be(4);
            archived.PrevailingActivationRuleName.Should().Be("A");
            archived.CreatedDate.Should().Be(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc));
        }

        [Fact]
        public void ADocumentWithNeitherElevationNorCountReadsAsZeroAndActivationsKeepTheirFlags()
        {
            var archived = Read(new ArchivedTransactionRow(Guid.NewGuid(), reference, null,
                """{"activation":{"A":{"visible":true,"forced":false},"B":{"visible":false,"forced":true}},"shadowActivation":{"S":{"visible":true,"forced":true}}}"""));

            using var scope = new AssertionScope();
            archived.ResponseElevation.Value.Should().Be(0);
            archived.ActivationRuleCount.Should().Be(0);
            archived.Activation["A"].Should().Be(new ReplayArchivedActivation(true, false));
            archived.Activation["B"].Should().Be(new ReplayArchivedActivation(false, true));
            archived.ShadowActivation["S"].Should().Be(new ReplayArchivedActivation(true, true));
        }

        [Fact]
        public void CountersKeepOnlyNumericValuesAndTagsKeepOnlyStringsAndDateLikePayloadTextStaysText()
        {
            var archived = Read(new ArchivedTransactionRow(Guid.NewGuid(), reference, rowCreated, Document));
            var parsed = ReplayArchivedTransactionReader.Parse(Document);

            using var scope = new AssertionScope();
            archived.Abstraction.Should().ContainKey("Velocity").WhoseValue.Should().Be(4);
            archived.Abstraction.Should().NotContainKey("Bad");
            archived.TtlCounter["T"].Should().Be(2.5);
            archived.Tag.Should().Equal("a", "b");
            parsed["payload"]!["When"]!.Type.Should().Be(Newtonsoft.Json.Linq.JTokenType.String);
        }
    }
}