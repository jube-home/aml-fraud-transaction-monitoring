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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Service.Query.SanctionEntryImport;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.Service.Query.SanctionEntryImportJobs
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class SanctionEntryImportJobTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<int> sourceIds = [];

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.SanctionEntryImport.Where(w => w.StatusId == 1 || w.StatusId == 2)
                .Set(s => s.StatusId, (short?)4).UpdateAsync();
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var importIds = await dbContext.SanctionEntryImport
                .Where(w => sourceIds.Contains(w.SanctionEntrySourceId ?? 0)).Select(s => s.Id).ToListAsync();

            await dbContext.SanctionEntryImportFile.Where(w => importIds.Contains(w.SanctionEntryImportId))
                .DeleteAsync();
            await dbContext.SanctionEntryRejection.Where(w => sourceIds.Contains(w.SanctionEntrySourceId ?? 0))
                .DeleteAsync();
            await dbContext.SanctionEntry.Where(w => sourceIds.Contains(w.SanctionEntrySourceId ?? 0)).DeleteAsync();
            await dbContext.SanctionEntryImport.Where(w => importIds.Contains(w.Id)).DeleteAsync();
            await dbContext.SanctionEntrySource.Where(w => sourceIds.Contains(w.Id)).DeleteAsync();
        }

        private SanctionEntryImportJob Job()
        {
            return new SanctionEntryImportJob(fx.ConnectionString, TestLog.NoOp);
        }

        private async Task<int> SourceAsync(DbContext dbContext)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new SanctionEntrySource
            {
                Name = $"{DatabaseFixture.Prefix}Source{Guid.NewGuid():N}"[..40],
                Severity = 1,
                Delimiter = ',',
                MultiPartStringIndex = "0",
                ReferenceIndex = 1,
                Skip = 1
            });

            sourceIds.Add(id);

            return id;
        }

        private static async Task<SanctionEntryImport> UploadAsync(DbContext dbContext, int sourceId, string? csv,
            SanctionEntryImportStatus status = SanctionEntryImportStatus.Pending, string? claimedBy = null,
            DateTime? heartbeat = null)
        {
            var import = new SanctionEntryImport
            {
                SanctionEntrySourceId = sourceId,
                Guid = Guid.NewGuid(),
                StatusId = (short)status,
                FileName = "list.csv",
                ClaimedBy = claimedBy,
                HeartbeatDate = heartbeat,
                CreatedUser = "uploader",
                CreatedDate = DateTime.UtcNow
            };

            import.Id = await dbContext.InsertWithInt32IdentityAsync(import);

            if (csv != null)
            {
                await dbContext.InsertAsync(new SanctionEntryImportFile
                {
                    SanctionEntryImportId = import.Id,
                    Content = Encoding.UTF8.GetBytes(csv),
                    CreatedDate = DateTime.UtcNow
                });
            }

            return import;
        }

        private static Task<SanctionEntryImport> ReadAsync(DbContext dbContext, int id)
        {
            return dbContext.SanctionEntryImport.FirstAsync(w => w.Id == id);
        }

        [Fact]
        public async Task NothingIsImportedWhenNoUploadIsWaitingAsync()
        {
            (await Job().RunNextAsync("test")).Should().BeFalse();
        }

        [Fact]
        public async Task AnUploadIsImportedWithItsCountsUnderTheUploadersNameAndItsFileIsEmptiedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);

            var upload = await UploadAsync(dbContext, sourceId,
                "Name,Reference\r\nRobert Mugabe,REF001\r\nSomeone Else,REF002\r\n");

            (await Job().RunNextAsync("node-1")).Should().BeTrue();

            var done = await ReadAsync(dbContext, upload.Id);

            done.StatusId.Should().Be((short)SanctionEntryImportStatus.Succeeded);
            done.Successful.Should().Be(1);
            done.ClaimedBy.Should().Be("node-1");
            done.TotalRows.Should().Be(2);
            done.InsertedCount.Should().Be(2);
            done.RemovedCount.Should().Be(0);
            done.ErrorMessage.Should().BeNull();
            done.EndDate.Should().NotBeNull();

            (await dbContext.SanctionEntry.Where(w => w.SanctionEntrySourceId == sourceId).ToListAsync())
                .Should().HaveCount(2).And.OnlyContain(e => e.CreatedUser == "uploader");

            (await dbContext.SanctionEntryImportFile.FirstAsync(w => w.SanctionEntryImportId == upload.Id))
                .Content.Should().BeEmpty();
        }

        [Fact]
        public async Task ASecondUploadRemovesTheEntriesTheNewFileNoLongerHoldsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);

            await UploadAsync(dbContext, sourceId, "Name,Reference\r\nRobert Mugabe,REF001\r\nSomeone Else,REF002\r\n");
            await Job().RunNextAsync("test");

            var second = await UploadAsync(dbContext, sourceId, "Name,Reference\r\nRobert Mugabe,REF001\r\n");
            await Job().RunNextAsync("test");

            var done = await ReadAsync(dbContext, second.Id);

            done.StatusId.Should().Be((short)SanctionEntryImportStatus.Succeeded);
            done.UnchangedCount.Should().Be(1);
            done.RemovedCount.Should().Be(1);
        }

        [Fact]
        public async Task AnUploadWhoseFileIsNoLongerHeldFailsWithAPlainReasonAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);
            var upload = await UploadAsync(dbContext, sourceId, null);

            (await Job().RunNextAsync("test")).Should().BeTrue();

            var failed = await ReadAsync(dbContext, upload.Id);

            failed.StatusId.Should().Be((short)SanctionEntryImportStatus.Failed);
            failed.Successful.Should().Be(0);
            failed.ErrorMessage.Should().Be(SanctionEntryImportJob.MissingFileError);
        }

        [Fact]
        public async Task AnUploadWaitsWhileAnotherForTheSameSourceIsBeingImportedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);

            await UploadAsync(dbContext, sourceId, "Name,Reference\r\nA B,R1\r\n", SanctionEntryImportStatus.Running,
                "other-node", DateTime.UtcNow);

            var waiting = await UploadAsync(dbContext, sourceId, "Name,Reference\r\nC D,R2\r\n");

            (await Job().RunNextAsync("test")).Should().BeFalse();
            (await ReadAsync(dbContext, waiting.Id)).StatusId.Should().Be((short)SanctionEntryImportStatus.Pending);
        }

        [Fact]
        public async Task AnUploadWhoseNodeWentQuietIsFailedAsStaleAndTheNextOneIsImportedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);

            var stale = await UploadAsync(dbContext, sourceId, "Name,Reference\r\nA B,R1\r\n",
                SanctionEntryImportStatus.Running, "gone-node",
                DateTime.UtcNow - SanctionEntryImportJob.StaleAfter - TimeSpan.FromMinutes(1));

            var next = await UploadAsync(dbContext, sourceId, "Name,Reference\r\nC D,R2\r\n");

            (await Job().RunNextAsync("test")).Should().BeTrue();

            var failed = await ReadAsync(dbContext, stale.Id);

            failed.StatusId.Should().Be((short)SanctionEntryImportStatus.Failed);
            failed.ErrorMessage.Should().Be(SanctionEntryImportJob.StaleError);
            (await ReadAsync(dbContext, next.Id)).StatusId.Should().Be((short)SanctionEntryImportStatus.Succeeded);
        }

        [Fact]
        public async Task ALoadByTheSanctionsLoaderIsNeverFailedAsStaleAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);

            var loader = await UploadAsync(dbContext, sourceId, null, SanctionEntryImportStatus.Running, null,
                DateTime.UtcNow.AddHours(-3));

            (await Job().RunNextAsync("test")).Should().BeFalse();
            (await ReadAsync(dbContext, loader.Id)).StatusId.Should().Be((short)SanctionEntryImportStatus.Running);
        }
    }
}