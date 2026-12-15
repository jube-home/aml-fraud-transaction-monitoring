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
using System.Linq;
using FluentAssertions;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Query.GetCaseKeyJournalPayloadScanRowsQuery;
using Jube.Dto.Options;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.Service.Query.ArchiveKeyFields.Models;
using Jube.Service.Query.CaseKeyJournal;
using Xunit;

namespace Jube.Test.Service.Query.CaseKeyJournal
{
    [Trait("Category", "Unit")]
    public sealed class JournalLanePayloadScanTests
    {
        private static readonly JournalLane caseKey = new("AccountId", "Test1");

        private static ArchiveKeyField Field(bool isArchiveKey, params string[] path)
        {
            return new ArchiveKeyField(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, Guid.NewGuid(), path[^1],
                1,
                ArchiveKeyValueColumn.String, 0, path, ArchiveKeyExtraction.Value, isArchiveKey, null);
        }

        [Fact]
        public void AnArchiveKeyCaseKeyTakesTheIndexedLane()
        {
            var resolution = new ArchiveKeyResolution(ArchiveKeyResolutionState.Resolved,
                Field(true, "payload", "AccountId"), ArchiveKeyPredicate.ForEntryKey("Test1"));

            JournalLanes.PayloadScanOf(resolution, caseKey).Should().BeNull();
        }

        [Fact]
        public void ACaseKeyThatIsAFieldButNotAnArchiveKeyFallsBackToTheJsonScanOfItsPath()
        {
            var resolution = new ArchiveKeyResolution(ArchiveKeyResolutionState.NotArchiveKey,
                Field(false, "payload", "AccountId"), null);

            var scan = JournalLanes.PayloadScanOf(resolution, caseKey);

            scan.Should().NotBeNull();
            scan!.Facet.Should().Be("payload");
            scan.Member.Should().Be("AccountId");
            scan.Value.Should().Be("Test1");
        }

        [Fact]
        public void ACaseKeyTheModelDoesNotKnowIsScannedInThePayloadByNameAsVersionOneDid()
        {
            var resolution = new ArchiveKeyResolution(ArchiveKeyResolutionState.NotArchiveKey, null, null);

            var scan = JournalLanes.PayloadScanOf(resolution, caseKey);

            scan.Should().NotBeNull();
            scan!.Facet.Should().Be("payload");
            scan.Member.Should().Be("AccountId");
        }

        [Fact]
        public void ANestedFieldThatIsNotAnArchiveKeyIsScannedInThePayloadByTheKey()
        {
            var resolution = new ArchiveKeyResolution(ArchiveKeyResolutionState.NotArchiveKey,
                Field(false, "payload", "card", "bin"), null);

            var scan = JournalLanes.PayloadScanOf(resolution, new JournalLane("bin", "411111"));

            scan!.Facet.Should().Be("payload");
            scan.Member.Should().Be("bin");
        }

        [Theory]
        [InlineData(ArchiveKeyResolutionState.ValueInvalid)]
        [InlineData(ArchiveKeyResolutionState.NotLookupable)]
        [InlineData(ArchiveKeyResolutionState.OperatorNotAllowed)]
        public void AnArchiveKeyThatCannotBeReadStillFailsRatherThanScanning(ArchiveKeyResolutionState state)
        {
            var resolution = new ArchiveKeyResolution(state, Field(true, "payload", "AccountId"), null);

            JournalLanes.PayloadScanOf(resolution, caseKey).Should().BeNull();
        }

        [Fact]
        public void ARangeLaneOnAFieldThatIsNotAnArchiveKeyIsNotScanned()
        {
            var resolution = new ArchiveKeyResolution(ArchiveKeyResolutionState.NotArchiveKey,
                Field(false, "payload", "Amount"), null);

            JournalLanes.PayloadScanOf(resolution,
                    new JournalLane("Amount", "1", ArchiveKeyLookupOperator.Between, "10"))
                .Should().BeNull();
        }

        [Theory]
        [InlineData(null, 100)]
        [InlineData(250, 250)]
        [InlineData(5000, 1000)]
        [InlineData(0, 1)]
        public void TheScanUsesVersionOnePageSize(int? requested, int expected)
        {
            GetCaseKeyJournalPayloadScanRowsQuery.LimitOf(requested).Should().Be(expected);
        }

        [Fact]
        public void TheScanStatementReadsTheStoredJsonByPathWithEveryValueBound()
        {
            var tokens = new List<object>();

            var sql = GetCaseKeyJournalPayloadScanRowsQuery.Statement(7, "user", "payload", "AccountId", "Test1",
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                0, 0, 101, tokens);

            sql.Should().Contain("a.\"Json\" -> ((@3)::text) ->> ((@4)::text) = (@5)");
            sql.Should().NotContain("\"ArchiveKey\"");
            sql.Should().EndWith($"order by a.\"Id\" desc limit (@{tokens.Count})");
            tokens.Take(5).Should().Equal(7, "user", "payload", "AccountId", "Test1");
            tokens[^1].Should().Be(101);
        }
    }
}