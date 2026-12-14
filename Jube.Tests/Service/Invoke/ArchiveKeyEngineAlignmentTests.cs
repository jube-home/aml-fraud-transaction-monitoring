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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Service.Invoke.Models;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyEngineAlignmentTests(
        ArchiveKeyEngineAdaptationFixture fixture,
        DatabaseFixture database)
        : IClassFixture<ArchiveKeyEngineAdaptationFixture>, IAsyncLifetime
    {
        private const string ClaimedBy = "ZzEngineAlignmentNode";

        private static readonly ArchiveKeyReindexOptions options = new(1000, 0, 0);

        private readonly List<Guid> archiveGuids = [];

        private ModelScaffold? model;

        private ModelScaffold Model => model ?? throw new InvalidOperationException();

        public async Task InitializeAsync()
        {
            await ArchiveKeyEngineProbe.ApplySeedAsync();

            model = await fixture.CreateIsolatedAsync(new ModelScaffoldOptions
            {
                SourceModelId = await ArchiveKeyEngineProbe.SeededModelIdAsync(),
                ModelGuid = null
            }, ArchiveKeyEngineProbe.FlagAllKindsAsync);
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = database.GetDbContext();

            await dbContext.ArchiveKeyReindex.Where(w => w.EntityAnalysisModelId == Model.ModelId)
                .DeleteAsync();

            await ArchiveKeySeed.CleanupAsync(dbContext, archiveGuids: archiveGuids);
        }

        [Fact]
        public async Task ATtlCounterKeyCarriesTheIncrementedValueThatTheArchivedJsonHoldsAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, ArchiveKeyEngineProbe.Request(5000));
            var entryGuid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(entryGuid);

            var archive = await ArchiveKeyEngineProbe.ArchivedJsonAsync(entryGuid);
            await ArchiveKeyEngineProbe.WaitForKeysAsync(entryGuid, 8);

            var archived = archive.SelectToken("ttlCounter.DeclinesByAccount")!.ToObject<double>();
            var row = await ArchiveKeyEngineProbe.KeyRowAsync(entryGuid, (int)ArchiveKeyProcessingType.TtlCounter,
                "DeclinesByAccount");

            archived.Should().BeGreaterThan(0);
            row.Should().NotBeNull();
            Convert.ToDouble(row!["KeyValueLong"], CultureInfo.InvariantCulture).Should().Be(archived);
        }

        [Fact]
        public async Task AReindexOverRowsTheEngineWroteForEveryKindInsertsAndUpdatesNothingAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, ArchiveKeyEngineProbe.Request(5000));
            var entryGuid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(entryGuid);

            await ArchiveKeyEngineProbe.ArchivedJsonAsync(entryGuid);
            await ArchiveKeyEngineProbe.WaitForKeysAsync(entryGuid, 8);

            var state = await ArchiveKeyEngineProbe.SnapshotAsync(Model);

            state.ArchiveKeys.Should().HaveCount(8);

            var job = new ArchiveKeyReindexJob(ModelScaffold.ConnectionString, TestLog.NoOp, options);

            await job.RunCycleAsync(ClaimedBy);

            await AssertQuietAsync(state);

            await using (var dbContext = database.GetDbContext())
            {
                foreach (var row in await dbContext.ArchiveKeyReindex
                             .Where(w => w.EntityAnalysisModelId == Model.ModelId && w.Deleted == 0).ToListAsync())
                {
                    ArchiveKeyReindexRequeue.Apply(row, ArchiveKeyReindexStatus.Pending,
                        ArchiveKeyReindexRequestKind.Manual, "ZzEngineAlignment", DateTime.UtcNow, DateTime.UtcNow);

                    await dbContext.UpdateAsync(row);
                }
            }

            await job.RunCycleAsync(ClaimedBy);

            await AssertQuietAsync(state);
        }

        private async Task AssertQuietAsync(Jube.Engine.Integrity.EngineModelState state)
        {
            await using var dbContext = database.GetDbContext();

            var rows = await dbContext.ArchiveKeyReindex
                .Where(w => w.EntityAnalysisModelId == Model.ModelId && w.Deleted == 0).ToListAsync();

            rows.Should().HaveCount(state.ArchiveKeys!.Count);

            foreach (var declared in state.ArchiveKeys!)
            {
                var row = rows.Single(s => s.SourceGuid == declared.SourceGuid);

                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed, declared.Key);
                row.Scanned.Should().BeGreaterThan(0, declared.Key);
                row.WithValue.Should().BeGreaterThan(0, declared.Key);
                row.Inserted.Should().Be(0, declared.Key);
                row.Updated.Should().Be(0, declared.Key);
                row.CastFailed.Should().Be(0, declared.Key);
                row.SampleMismatched.Should().Be(0, declared.Key);
            }
        }
    }
}