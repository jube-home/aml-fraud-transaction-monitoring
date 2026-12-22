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
using System.Security.Cryptography;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Data.Query.GetCaseEventByCaseKeyValueQuery;
using Jube.Data.Query.GetCaseKeyJournalPayloadScanRowsQuery;
using Jube.Data.Query.GetCaseNoteByCaseKeyValueQuery;
using Jube.Data.Query.GetCaseWorkflowXPathByCaseWorkflowIdQuery;
using Jube.Data.Repository;
using Jube.Test.Audit.Platform.Support.UpgradedClient;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "SeedState")]
    [Collection(UpgradedClientCollection.Name)]
    public sealed class UpgradedClientCasesAuditTests(UpgradedClientFixture fixture)
    {
        private const string MigratedDocumentNote = "Migrated Document";

        [Fact]
        public async Task EveryCaseKeepsItsKeyStatusLockDiaryAndClosedStateAsync()
        {
            await using var db = fixture.Database.GetDbContext();
            var repository = new CaseRepository(db, UpgradedClientFixture.AdminUser);

            using var scope = new AssertionScope();

            fixture.CasesBefore.Should().NotBeEmpty("the client dump holds worked cases");

            foreach (var before in fixture.CasesBefore)
            {
                var after = await repository.GetByIdAsync(before.Id);

                after.Should().NotBeNull($"case {before.Id} is visible to the client's own administrator");
                after.CaseKey.Should().Be(before.CaseKey);
                after.CaseKeyValue.Should().Be(before.CaseKeyValue);
                after.CaseWorkflowStatusGuid.ToString().Should().Be(before.StatusGuid);
                ((int)(after.Locked ?? 0)).Should().Be(before.Locked);
                ((int)(after.Diary ?? 0)).Should().Be(before.Diary);
                ((int)(after.ClosedStatusId ?? 0)).Should().Be(before.ClosedStatusId);
            }
        }

        [Fact]
        public async Task EveryNoteAndEventTheCaseHeldIsStillReturnedAsync()
        {
            await using var db = fixture.Database.GetDbContext();
            var notes = new GetCaseNoteByCaseKeyValueQuery(db, UpgradedClientFixture.AdminUser);
            var events = new GetCaseEventByCaseKeyValueQuery(db, UpgradedClientFixture.AdminUser);

            using var scope = new AssertionScope();

            foreach (var before in fixture.CasesBefore)
            {
                var returnedNotes = (await notes.ExecuteAsync(before.CaseKey, before.CaseKeyValue))
                    .Where(w => w.CaseId == before.Id && w.Note != MigratedDocumentNote).ToList();
                var returnedEvents = (await events.ExecuteAsync(before.CaseKey, before.CaseKeyValue))
                    .Where(w => w.CaseId == before.Id).ToList();

                returnedNotes.Should().HaveCount(before.Notes, $"case {before.Id} keeps its notes");
                returnedEvents.Count.Should()
                    .BeGreaterThanOrEqualTo(before.Events, $"case {before.Id} keeps its events");
            }
        }

        [Fact]
        public async Task EveryCaseFileIsReturnedWithTheBytesItHadAsync()
        {
            await using var db = fixture.Database.GetDbContext();
            var files = new CaseFileRepository(db, UpgradedClientFixture.AdminUser);

            using var scope = new AssertionScope();

            foreach (var before in fixture.CasesBefore.Where(w => w.FileHashes.Length > 0))
            {
                var returned = (await files.GetByCaseKeyValueActiveOnlyAsync(before.CaseKey, before.CaseKeyValue))
                    .Where(w => w.CaseId == before.Id)
                    .Select(s => Convert.ToHexStringLower(MD5.HashData(s.Object))).ToList();

                returned.Should().BeEquivalentTo(before.FileHashes, $"case {before.Id} keeps its files byte for byte");
            }
        }

        [Fact]
        public async Task TheExtractionListHoldsEveryXPathTheWorkflowHeldAsync()
        {
            await using var db = fixture.Database.GetDbContext();

            var returned = (await new GetCaseWorkflowXPathByCaseWorkflowIdQuery(db, UpgradedClientFixture.AdminUser)
                .ExecuteAsync(fixture.WorkflowGuid)).Select(s => s.Name).ToList();

            fixture.XPathNamesBefore.Should().NotBeEmpty();
            returned.Should().Contain(fixture.XPathNamesBefore,
                "every extraction the workflow held, the nested path included, still reaches the case page");
        }

        [Fact]
        public async Task TheJournalOfACaseKeyedOnAFieldThatIsNotAnArchiveKeyReturnsTheRowsOfThePayloadAsync()
        {
            using var scope = new AssertionScope();

            foreach (var before in fixture.CasesBefore.DistinctBy(d => (d.CaseKey, d.CaseKeyValue)))
            {
                var expected = await fixture.Database.ScalarAsync<int>($"""
                                                                        select count(*)::int from "Archive" a
                                                                        where a."EntityAnalysisModelId" = {fixture.ModelId}
                                                                          and a."Json" -> 'payload' ->> '{before.CaseKey}' = '{before.CaseKeyValue}'
                                                                        """);

                var returned = await new GetCaseKeyJournalPayloadScanRowsQuery(fixture.Database.ConnectionString,
                    TestLog.NoOp).ExecuteAsync(fixture.ModelId, UpgradedClientFixture.AdminUser,
                    "payload", before.CaseKey, before.CaseKeyValue, DateTime.UtcNow.AddYears(-30),
                    DateTime.UtcNow.AddYears(30), 0, 0, 1000);

                returned.Should().HaveCount(expected,
                    $"{before.CaseKey} = {before.CaseKeyValue} journals the archive rows of the payload");
            }
        }
    }
}