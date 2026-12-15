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
using Jube.Dto.Options;
using Jube.Service.Exceptions.Repository.SanctionEntryImport;
using Jube.Service.Query.SanctionEntryImport;
using Jube.Service.Reactivity;
using Jube.Service.Repository.SanctionEntryImport;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.Service.Repository.SanctionEntryImports
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class SanctionEntryImportServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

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
            await dbContext.SanctionEntry.Where(w => sourceIds.Contains(w.SanctionEntrySourceId ?? 0)).DeleteAsync();
            await dbContext.SanctionEntryImport.Where(w => importIds.Contains(w.Id)).DeleteAsync();
            await dbContext.SanctionEntrySource.Where(w => sourceIds.Contains(w.Id)).DeleteAsync();
        }

        private static Task<SanctionEntryImportService> ServiceAsync(DbContext dbContext, string? userName,
            ILog? auditLog = null)
        {
            return SanctionEntryImportService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        private async Task<int> SourceAsync(DbContext dbContext)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.SanctionEntrySource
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

        private static async Task<Data.Poco.SanctionEntryImport> ImportAsync(DbContext dbContext, int sourceId,
            SanctionEntryImportStatus? status, string? error = null, string? csv = null)
        {
            var import = new Data.Poco.SanctionEntryImport
            {
                SanctionEntrySourceId = sourceId,
                Guid = Guid.NewGuid(),
                StatusId = (short?)status,
                Successful = status == SanctionEntryImportStatus.Succeeded ? (byte)1 : (byte)0,
                ErrorMessage = error,
                FileName = csv == null ? null : "list.csv",
                CreatedUser = "uploader",
                CreatedDate = DateTime.UtcNow
            };

            import.Id = await dbContext.InsertWithInt32IdentityAsync(import);

            if (csv != null)
            {
                await dbContext.InsertAsync(new Data.Poco.SanctionEntryImportFile
                {
                    SanctionEntryImportId = import.Id,
                    Content = Encoding.UTF8.GetBytes(csv),
                    CreatedDate = DateTime.UtcNow
                });
            }

            return import;
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task AServiceIsRefusedWithoutAnAuthenticatedUserAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            await ((Func<Task>)(() => ServiceAsync(dbContext, userName))).Should()
                .ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task EveryOperationIsForTheLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.ListAsync())).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => service.GetAsync(Guid.NewGuid()))).Should().ThrowAsync<ForbiddenException>();

            SanctionEntryImportService.RequiresLandlord.Should().BeTrue();
            SanctionEntryImportService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task AnImportThatDoesNotExistIsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            await ((Func<Task>)(() => service.GetAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task TheImportsOfASourceAreListedNewestFirstAndNoMoreThanAskedForAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);
            var otherSourceId = await SourceAsync(dbContext);
            var first = await ImportAsync(dbContext, sourceId, SanctionEntryImportStatus.Succeeded);
            var second = await ImportAsync(dbContext, sourceId, SanctionEntryImportStatus.Failed);
            await ImportAsync(dbContext, otherSourceId, SanctionEntryImportStatus.Succeeded);
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.ListAsync(sourceId)).Select(s => s.Guid).Should()
                .Equal(second.Guid!.Value, first.Guid!.Value);
            (await service.ListAsync(sourceId, 1)).Select(s => s.Guid).Should().Equal(second.Guid!.Value);
            (await service.ListAsync()).Should().Contain(w => w.SanctionEntrySourceId == otherSourceId);
        }

        [Fact]
        public async Task TheReasonOfAFailedImportIsGivenOnlyWhenItIsOneOfThePlainOnesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);

            var plain = await ImportAsync(dbContext, sourceId, SanctionEntryImportStatus.Failed,
                SanctionEntryImportJob.IncompleteError);

            var raw = await ImportAsync(dbContext, sourceId, SanctionEntryImportStatus.Failed,
                "42P01: relation \"SanctionEntry\" does not exist");

            var legacy = await ImportAsync(dbContext, sourceId, null, "anything");
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.GetAsync(plain.Guid!.Value)).Error.Should().Be(SanctionEntryImportJob.IncompleteError);
            (await service.GetAsync(raw.Guid!.Value)).Error.Should().Be(SanctionEntryImportJob.FailedError);

            var old = await service.GetAsync(legacy.Guid!.Value);

            old.StatusId.Should().Be((int)SanctionEntryImportStatus.Failed);
            old.Error.Should().Be(SanctionEntryImportJob.FailedError);
        }

        [Fact]
        public async Task AGetThatWaitsAnswersWhenTheImportEndsAndOtherwiseReturnsItStillPendingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var sourceId = await SourceAsync(dbContext);

            var upload = await ImportAsync(dbContext, sourceId, SanctionEntryImportStatus.Pending,
                csv: "Name,Reference\r\nRobert Mugabe,REF001\r\n");

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.GetAsync(upload.Guid!.Value, 1)).StatusId.Should()
                .Be((int)SanctionEntryImportStatus.Pending);

            var importing = Task.Run(async () =>
            {
                await Task.Delay(300);
                await new SanctionEntryImportJob(fx.ConnectionString, TestLog.NoOp).RunNextAsync("test");
            });

            var done = await service.GetAsync(upload.Guid!.Value, 30);

            done.StatusId.Should().Be((int)SanctionEntryImportStatus.Succeeded);
            done.InsertedCount.Should().Be(1);
            done.FileName.Should().Be("list.csv");

            await importing;
        }

        [Fact]
        public async Task AReadWritesOneAuditLineAsync()
        {
            var audit = new TestLog();

            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser, audit);

            await service.ListAsync();

            audit.Entries.Should().ContainSingle(e => e.Message.Contains("SanctionEntryImport")
                                                      && e.Message.Contains("List"));
        }
    }
}