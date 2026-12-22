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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Analytics.Datasets.Models;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.Preservation;
using Jube.Preservation.Exceptions;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Query.ExhaustiveInstanceDatasetUpload;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ExhaustiveInstanceDatasetUploadPreservationTests(DatabaseFixture fx)
    {
        private const string SucceededName = "Succeeded upload";
        private const string RejectedName = "Rejected upload";
        private const string PendingName = "Pending upload";
        private const string RunningName = "Running upload";

        private static readonly byte[] pendingBytes = [1, 2, 3, 4, 5, 6, 7, 8, 9];

        private readonly PreservationHarness harness = new(fx);

        private static async Task<ExhaustiveInstanceDatasetUpload> InsertUploadAsync(DbContext db, int tenantId,
            string name, ExhaustiveInstanceDatasetUploadStatus status, byte[] content, int? datasetId = null,
            DatasetKind kind = DatasetKind.Csv, string? reportJson = null)
        {
            var upload = new ExhaustiveInstanceDatasetUpload
            {
                Guid = Guid.NewGuid(), TenantRegistryId = tenantId, DatasetKindId = kind, Name = name,
                Source = "file.csv", SizeBytes = content.Length, StatusId = (byte)status, ReportJson = reportJson,
                DatasetId = datasetId, CreatedUser = "ZzUploader",
                CreatedDate = DateTime.UtcNow.AddMinutes(-10),
                StartDate = status is ExhaustiveInstanceDatasetUploadStatus.Pending
                    ? null
                    : DateTime.UtcNow.AddMinutes(-9),
                EndDate = status is ExhaustiveInstanceDatasetUploadStatus.Pending
                    or ExhaustiveInstanceDatasetUploadStatus.Running
                    ? null
                    : DateTime.UtcNow.AddMinutes(-8),
                HeartbeatDate = status is ExhaustiveInstanceDatasetUploadStatus.Running ? DateTime.UtcNow : null,
                ClaimedBy = status is ExhaustiveInstanceDatasetUploadStatus.Running ? "node-a" : null,
                ErrorMessage = status is ExhaustiveInstanceDatasetUploadStatus.Failed ? "Could not be read." : null
            };

            upload.Id = await db.InsertWithInt32IdentityAsync(upload);

            await db.InsertAsync(new ExhaustiveInstanceDatasetUploadFile
            {
                ExhaustiveInstanceDatasetUploadId = upload.Id, Content = content,
                CreatedDate = DateTime.UtcNow.AddMinutes(-10)
            });

            return upload;
        }

        private async Task<(PreservationTenant Source, PreservationTenant Target, ExhaustiveInstanceCsv Dataset,
            Dictionary<string, ExhaustiveInstanceDatasetUpload> Uploads)> SeedAsync(string label)
        {
            var source = await harness.CreateTenantAsync($"{label}S");
            var target = await harness.CreateTenantAsync($"{label}T");

            await using var db = fx.GetDbContext();

            var dataset = await new ExhaustiveInstanceDatasetRepository(db, source.Id).InsertAsync(
                new ExhaustiveInstanceCsv
                {
                    Name = $"{DatabaseFixture.Prefix}PaUp{Guid.NewGuid():N}"[..40], ColumnsJson = "[]", StatusId = 1,
                    RowCount = 0
                });

            var uploads = new Dictionary<string, ExhaustiveInstanceDatasetUpload>
            {
                [SucceededName] = await InsertUploadAsync(db, source.Id, SucceededName,
                    ExhaustiveInstanceDatasetUploadStatus.Succeeded, [], dataset.Id),
                [RejectedName] = await InsertUploadAsync(db, source.Id, RejectedName,
                    ExhaustiveInstanceDatasetUploadStatus.Rejected, [], null, DatasetKind.Json,
                    "{\"errors\":[{\"code\":\"x\"}]}"),
                [PendingName] = await InsertUploadAsync(db, source.Id, PendingName,
                    ExhaustiveInstanceDatasetUploadStatus.Pending, pendingBytes),
                [RunningName] = await InsertUploadAsync(db, source.Id, RunningName,
                    ExhaustiveInstanceDatasetUploadStatus.Running, pendingBytes)
            };

            return (source, target, dataset, uploads);
        }

        private const string CsvContent = "Amount,Score,Fraud\n1,2,0\n3,4,1\n5,6,0\n7,8,1\n";

        private static readonly string connectionString =
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")
            ??
            "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=SuperSecretPasswordToChangeForPg;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=100;";

        private static PreservationImportExportOptionsDto Options(bool content = false)
        {
            return PreservationHarness.ExportOptionsFor(true, false, uploadContent: content);
        }

        private static async Task RemoveUploadsAsync(DbContext db, int tenantId)
        {
            var ids = await db.ExhaustiveInstanceDatasetUpload.Where(w => w.TenantRegistryId == tenantId)
                .Select(s => s.Id).ToListAsync();

            await db.ExhaustiveInstanceDatasetUploadFile
                .Where(w => ids.Contains(w.ExhaustiveInstanceDatasetUploadId)).DeleteAsync();
            await db.ExhaustiveInstanceDatasetUpload.Where(w => ids.Contains(w.Id)).DeleteAsync();
        }

        private static Task<List<ExhaustiveInstanceDatasetUpload>> LiveAsync(DbContext db, int tenantId)
        {
            return db.ExhaustiveInstanceDatasetUpload.Where(w => w.TenantRegistryId == tenantId
                                                                 && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync();
        }

        [Fact]
        public async Task TheUploadRecordsAreCarriedWithTheTenantsOwnRowsOnlyAndNoFileContentByDefaultAsync()
        {
            var (source, _, _, uploads) = await SeedAsync("Up1");
            var other = await harness.CreateTenantAsync("Up1O");

            await using var db = fx.GetDbContext();

            var foreign = await InsertUploadAsync(db, other.Id, "Foreign upload",
                ExhaustiveInstanceDatasetUploadStatus.Pending, [.. "\t\t"u8]);

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source, Options()));

            var carried = wrapper.Payload!.ExhaustiveInstanceDatasetUpload!.ToList();
            carried.Select(s => s.Guid).Should().BeEquivalentTo(uploads.Values.Select(s => s.Guid));
            carried.Should().NotContain(c => c.Guid == foreign.Guid);
            carried.Should().OnlyContain(o => o.TenantRegistryId == 0);
            wrapper.Payload.ExhaustiveInstanceDatasetUploadFile.Should().BeEmpty();
            wrapper.Options!.DatasetUploadContent.Should().BeFalse();
        }

        [Fact]
        public async Task WithTheContentOptionTheFilesAreCarriedWithTheirBytesAndThePackageRecordsItAsync()
        {
            var (source, _, _, uploads) = await SeedAsync("Up1c");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source, Options(true)));

            var files = wrapper.Payload!.ExhaustiveInstanceDatasetUploadFile!.ToList();
            files.Should().HaveCount(4);
            files.Select(s => s.ExhaustiveInstanceDatasetUploadId).Should()
                .BeEquivalentTo(uploads.Values.Select(s => s.Id));

            files.Single(s => s.ExhaustiveInstanceDatasetUploadId == uploads[PendingName].Id).Content.Should()
                .Equal(pendingBytes);

            wrapper.Options!.DatasetUploadContent.Should().BeTrue();
            wrapper.Options.Exhaustive.Should().BeTrue();
        }

        [Fact]
        public async Task TheContentOptionWithoutExhaustiveCarriesNothingAndIsNotRecordedAsOnAsync()
        {
            var (source, _, _, _) = await SeedAsync("Up1d");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(false, false, uploadContent: true)));

            wrapper.Payload!.ExhaustiveInstanceDatasetUpload.Should().BeNull();
            wrapper.Payload.ExhaustiveInstanceDatasetUploadFile.Should().BeNull();
            wrapper.Options!.DatasetUploadContent.Should().BeFalse();
        }

        [Fact]
        public async Task UploadsRestoreWithTheirBytesAsTheSnapshotWithRunningBecomingPendingAndTheGuidsKeptAsync()
        {
            var (source, target, dataset, uploads) = await SeedAsync("Up2");
            var bytes = await harness.ExportAsync(source, Options(true));

            await using var db = fx.GetDbContext();
            await RemoveUploadsAsync(db, source.Id);

            await harness.ImportAsync(target, bytes);

            var restored = await LiveAsync(db, target.Id);

            restored.Should().HaveCount(4);
            restored.Select(s => s.Guid).Should().BeEquivalentTo(uploads.Values.Select(s => s.Guid));
            restored.Select(s => s.Id).Should().NotIntersectWith(uploads.Values.Select(s => s.Id));

            var importedDataset = await db.ExhaustiveInstanceCsv.SingleAsync(w =>
                w.TenantRegistryId == target.Id && w.Name == dataset.Name && w.Deleted != 1);

            var succeeded = restored.Single(s => s.Name == SucceededName);
            succeeded.StatusId.Should().Be((byte)ExhaustiveInstanceDatasetUploadStatus.Succeeded);
            succeeded.DatasetId.Should().Be(importedDataset.Id);
            succeeded.CreatedUser.Should().Be("ZzUploader");
            succeeded.CreatedDate.Should().BeCloseTo(uploads[SucceededName].CreatedDate, TimeSpan.FromSeconds(1));
            succeeded.EndDate.Should().NotBeNull();

            var rejected = restored.Single(s => s.Name == RejectedName);
            rejected.StatusId.Should().Be((byte)ExhaustiveInstanceDatasetUploadStatus.Rejected);
            rejected.DatasetKindId.Should().Be(DatasetKind.Json);
            rejected.DatasetId.Should().BeNull();
            rejected.ReportJson.Should().Contain("\"code\"");

            foreach (var name in new[] { PendingName, RunningName })
            {
                var row = restored.Single(s => s.Name == name);

                row.StatusId.Should().Be((byte)ExhaustiveInstanceDatasetUploadStatus.Pending, name);
                row.ClaimedBy.Should().BeNull();
                row.HeartbeatDate.Should().BeNull();
                row.StartDate.Should().BeNull();
                row.EndDate.Should().BeNull();
                row.ErrorMessage.Should().BeNull();
                row.DatasetId.Should().BeNull();
            }

            var files = await db.ExhaustiveInstanceDatasetUploadFile
                .Where(w => restored.Select(s => s.Id).Contains(w.ExhaustiveInstanceDatasetUploadId)).ToListAsync();

            files.Should().HaveCount(4);
            files.Should().OnlyContain(o => o.Deleted == null);

            files.Single(s => s.ExhaustiveInstanceDatasetUploadId == restored.Single(r => r.Name == PendingName).Id)
                .Content.Should().Equal(pendingBytes);

            files.Single(s => s.ExhaustiveInstanceDatasetUploadId == restored.Single(r => r.Name == RunningName).Id)
                .Content.Should().Equal(pendingBytes);
        }

        [Fact]
        public async Task ImportingIntoAnotherTenantWhileTheSourceStaysLiveGivesTheCopiesNewGuidsAsync()
        {
            var (source, target, _, uploads) = await SeedAsync("Up2b");
            var bytes = await harness.ExportAsync(source, Options(true));

            await harness.ImportAsync(target, bytes);

            await using var db = fx.GetDbContext();

            var restored = await LiveAsync(db, target.Id);

            restored.Should().HaveCount(4);
            restored.Select(s => s.Guid).Should().NotIntersectWith(uploads.Values.Select(s => s.Guid));
            restored.Select(s => s.Guid).Should().OnlyHaveUniqueItems();

            (await LiveAsync(db, source.Id)).Should().HaveCount(4);
        }

        [Fact]
        public async Task WithoutTheContentAPendingOrRunningUploadIsRestoredFailedAndNeverClaimedByTheJobAsync()
        {
            var (source, target, _, _) = await SeedAsync("Up3");
            var bytes = await harness.ExportAsync(source, Options());

            await harness.ImportAsync(target, bytes);

            await using var db = fx.GetDbContext();
            var repository = new ExhaustiveInstanceDatasetUploadRepository(db);

            var restored = await LiveAsync(db, target.Id);

            foreach (var name in new[] { PendingName, RunningName })
            {
                var row = restored.Single(s => s.Name == name);

                row.StatusId.Should().Be((byte)ExhaustiveInstanceDatasetUploadStatus.Failed);
                row.ErrorMessage.Should().Contain("not read on import");
                row.ClaimedBy.Should().BeNull();
                row.HeartbeatDate.Should().BeNull();
                row.EndDate.Should().NotBeNull();

                (await repository.UpdatePendingToRunningAsync(row.Id, "test")).Should().Be(0);
            }

            restored.Should().NotContain(c => c.StatusId == (byte)ExhaustiveInstanceDatasetUploadStatus.Pending
                                              || c.StatusId == (byte)ExhaustiveInstanceDatasetUploadStatus.Running);

            (await repository.GetStaleIdsAsync(DateTime.UtcNow.AddYears(1))).Should()
                .NotIntersectWith(restored.Select(s => s.Id));

            (await repository.CountPendingOrRunningAsync(target.Id)).Should().Be(0);

            (await db.ExhaustiveInstanceDatasetUploadFile
                    .Where(w => restored.Select(s => s.Id).Contains(w.ExhaustiveInstanceDatasetUploadId)).ToListAsync())
                .Should().BeEmpty();
        }

        [Fact]
        public async Task ReimportingTheSamePackageIntoTheSameTenantTwiceLeavesExactlyOneLiveSetEqualToThePackageAsync()
        {
            var (source, _, _, uploads) = await SeedAsync("Up4");
            var bytes = await harness.ExportAsync(source, Options(true));

            await harness.ImportAsync(source, bytes);

            await using var db = fx.GetDbContext();

            var first = await LiveAsync(db, source.Id);
            first.Should().HaveCount(4);
            first.Select(s => s.Guid).Should().BeEquivalentTo(uploads.Values.Select(s => s.Guid));

            await harness.ImportAsync(source, bytes);

            var second = await LiveAsync(db, source.Id);
            second.Should().HaveCount(4);
            second.Select(s => s.Guid).Should().BeEquivalentTo(uploads.Values.Select(s => s.Guid));
            second.Select(s => s.Name).Should().BeEquivalentTo(uploads.Keys);

            second.Single(s => s.Name == PendingName).StatusId.Should()
                .Be((byte)ExhaustiveInstanceDatasetUploadStatus.Pending);

            second.Single(s => s.Name == RunningName).StatusId.Should()
                .Be((byte)ExhaustiveInstanceDatasetUploadStatus.Pending);

            var all = await db.ExhaustiveInstanceDatasetUpload.Where(w => w.TenantRegistryId == source.Id)
                .ToListAsync();

            all.Should().HaveCount(12);

            var deleted = all.Where(w => w.Deleted == 1).ToList();
            deleted.Should().HaveCount(8);
            deleted.Should().OnlyContain(o => o.DeletedDate != null && !string.IsNullOrEmpty(o.DeletedUser));

            var deletedFiles = await db.ExhaustiveInstanceDatasetUploadFile
                .Where(w => deleted.Select(s => s.Id).Contains(w.ExhaustiveInstanceDatasetUploadId)).ToListAsync();

            deletedFiles.Should().NotBeEmpty();
            deletedFiles.Should().OnlyContain(o => o.Deleted == 1 && o.Content.Length == 0 && o.DeletedDate != null);

            var liveFiles = await db.ExhaustiveInstanceDatasetUploadFile
                .Where(w => second.Select(s => s.Id).Contains(w.ExhaustiveInstanceDatasetUploadId)).ToListAsync();

            liveFiles.Should().HaveCount(4);
            liveFiles.Should().OnlyContain(o => o.Deleted == null);
        }

        [Fact]
        public async Task AnotherTenantsUploadsAreUntouchedByAnImportAndTheTargetsOwnAreLogicallyDeletedAsync()
        {
            var (source, target, _, _) = await SeedAsync("Up4b");
            var bystander = await harness.CreateTenantAsync("Up4bB");

            await using var db = fx.GetDbContext();

            var bystanderUpload = await InsertUploadAsync(db, bystander.Id, "Bystander upload",
                ExhaustiveInstanceDatasetUploadStatus.Pending, [4, 4, 4]);

            var targetUpload = await InsertUploadAsync(db, target.Id, "Target upload before",
                ExhaustiveInstanceDatasetUploadStatus.Pending, [5, 5]);

            await harness.ImportAsync(target, await harness.ExportAsync(source, Options(true)));

            var kept = await db.ExhaustiveInstanceDatasetUpload.SingleAsync(w => w.Id == bystanderUpload.Id);
            kept.Deleted.Should().BeNull();

            (await db.ExhaustiveInstanceDatasetUploadFile.SingleAsync(w =>
                w.ExhaustiveInstanceDatasetUploadId == bystanderUpload.Id)).Content.Should().Equal(4, 4, 4);

            var replaced = await db.ExhaustiveInstanceDatasetUpload.SingleAsync(w => w.Id == targetUpload.Id);
            replaced.Deleted.Should().Be(1);

            (await db.ExhaustiveInstanceDatasetUploadFile.SingleAsync(w =>
                w.ExhaustiveInstanceDatasetUploadId == targetUpload.Id)).Content.Should().BeEmpty();

            (await LiveAsync(db, target.Id)).Should().NotContain(c => c.Name == "Target upload before");
        }

        [Fact]
        public async Task ARestoredPendingUploadIsClaimedAndReadByTheJobIntoExactlyOneDatasetAsync()
        {
            var source = await harness.CreateTenantAsync("Up7S");
            var target = await harness.CreateTenantAsync("Up7T");

            await using var db = fx.GetDbContext();

            var name = $"{DatabaseFixture.Prefix}Up7{Guid.NewGuid():N}"[..40];

            await InsertUploadAsync(db, source.Id, name, ExhaustiveInstanceDatasetUploadStatus.Running,
                System.Text.Encoding.UTF8.GetBytes(CsvContent));

            await harness.ImportAsync(target, await harness.ExportAsync(source, Options(true)));
            await RemoveUploadsAsync(db, source.Id);

            var restored = (await LiveAsync(db, target.Id)).Single();
            restored.StatusId.Should().Be((byte)ExhaustiveInstanceDatasetUploadStatus.Pending);

            var job = new ExhaustiveInstanceDatasetUploadJob(connectionString, TestLog.NoOp,
                DatasetLimits.Default);

            (await job.RunAsync(restored.Id, "test")).Should().BeTrue();

            var read = await db.ExhaustiveInstanceDatasetUpload.SingleAsync(w => w.Id == restored.Id);
            read.StatusId.Should().Be((byte)ExhaustiveInstanceDatasetUploadStatus.Succeeded);
            read.DatasetId.Should().NotBeNull();

            var datasets = await db.ExhaustiveInstanceCsv
                .Where(w => w.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null)).ToListAsync();

            datasets.Should().ContainSingle(c => c.Id == read.DatasetId && c.Name == name);

            (await db.ExhaustiveInstanceCsvRow.CountAsync(w => w.DatasetId == read.DatasetId)).Should().Be(4);

            (await db.ExhaustiveInstanceDatasetUploadFile.SingleAsync(w =>
                w.ExhaustiveInstanceDatasetUploadId == restored.Id)).Content.Should().BeEmpty();

            (await job.RunAsync(restored.Id, "test")).Should().BeFalse();

            (await db.ExhaustiveInstanceCsv
                    .CountAsync(w => w.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null)))
                .Should().Be(1);

            await db.ExhaustiveInstanceCsvRow.Where(w => w.DatasetId == read.DatasetId).DeleteAsync();
            await db.ExhaustiveInstanceCsv.Where(w => w.Id == read.DatasetId).DeleteAsync();
        }

        [Fact]
        public async Task ASucceededUploadIsRestoredWithItsDatasetAndIsNeverReadAgainAsync()
        {
            var (source, target, _, _) = await SeedAsync("Up8");
            var bytes = await harness.ExportAsync(source, Options(true));

            await harness.ImportAsync(target, bytes);

            await using var db = fx.GetDbContext();

            var restored = (await LiveAsync(db, target.Id)).Single(s => s.Name == SucceededName);
            restored.DatasetId.Should().NotBeNull();

            var job = new ExhaustiveInstanceDatasetUploadJob(connectionString, TestLog.NoOp,
                DatasetLimits.Default);

            (await job.RunAsync(restored.Id, "test")).Should().BeFalse();

            (await db.ExhaustiveInstanceCsv
                    .CountAsync(w => w.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null)))
                .Should().Be(1);
        }

        [Fact]
        public async Task AFailureLateInThePackageLeavesTheTenantsOwnUploadsExactlyAsTheyWereAsync()
        {
            var (source, target, _, _) = await SeedAsync("Up9");
            var targetModel = await harness.CreateModelAsync(source, "Up9S");

            await using var db = fx.GetDbContext();
            await AdvancedAnalyticsSeed.SeedAsync(db, source.Id, targetModel, "Up9S");

            var targetUpload = await InsertUploadAsync(db, target.Id, "Target survivor",
                ExhaustiveInstanceDatasetUploadStatus.Pending, [7, 7, 7]);

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, uploadContent: true)));

            wrapper.Payload!.AdvancedAnalytics!.Instances!.First().Name = new string('n', 5000);

            var exception = await Record.ExceptionAsync(() =>
                harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper)));

            exception.Should().BeOfType<InvalidPreservationFileException>();

            var live = await LiveAsync(db, target.Id);
            live.Should().ContainSingle();
            live[0].Id.Should().Be(targetUpload.Id);
            live[0].Deleted.Should().BeNull();

            (await db.ExhaustiveInstanceDatasetUploadFile.SingleAsync(w =>
                w.ExhaustiveInstanceDatasetUploadId == targetUpload.Id)).Content.Should().Equal(7, 7, 7);

            (await db.ExhaustiveInstanceDatasetUpload.CountAsync(w => w.TenantRegistryId == target.Id)).Should()
                .Be(1);
        }

        [Fact]
        public async Task APackageExportedWithoutTheExhaustiveOptionCarriesNoUploadsAsync()
        {
            var (source, _, _, _) = await SeedAsync("Up5");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor()));

            wrapper.Payload!.ExhaustiveInstanceDatasetUpload.Should().BeNull();
            wrapper.Payload.ExhaustiveInstanceDatasetUploadFile.Should().BeNull();
        }

        [Fact]
        public async Task ALogicallyDeletedUploadIsInvisibleToTheServiceReadersTheClaimAndTheQueueLimitAsync()
        {
            var tenant = await harness.CreateTenantAsync("Up10");

            await using var db = fx.GetDbContext();

            var pending = await InsertUploadAsync(db, tenant.Id, "Doomed",
                ExhaustiveInstanceDatasetUploadStatus.Pending,
                [1, 2, 3]);

            var repository = new ExhaustiveInstanceDatasetUploadRepository(db);
            var files = new ExhaustiveInstanceDatasetUploadFileRepository(db);

            (await repository.CountPendingOrRunningAsync(tenant.Id)).Should().Be(1);

            await files.LogicallyDeleteByExhaustiveInstanceDatasetUploadIdsAsync([pending.Id], "tester");
            await repository.LogicallyDeleteByIdsAsync([pending.Id], "tester");

            (await repository.GetByIdAsync(pending.Id)).Should().BeNull();
            (await repository.GetByGuidAsync(pending.Guid, tenant.Id)).Should().BeNull();
            (await repository.GetByTenantRegistryIdAsync(tenant.Id)).Should().BeEmpty();
            (await repository.GetGuidsInUseAsync([pending.Guid])).Should().BeEmpty();
            (await repository.CountPendingOrRunningAsync(tenant.Id)).Should().Be(0);
            (await repository.NameExistsPendingOrRunningAsync(tenant.Id, "Doomed")).Should().BeFalse();
            (await repository.UpdatePendingToRunningAsync(pending.Id, "node")).Should().Be(0);
            (await files.GetByExhaustiveInstanceDatasetUploadIdAsync(pending.Id)).Should().BeNull();

            var job = new ExhaustiveInstanceDatasetUploadJob(connectionString, TestLog.NoOp,
                DatasetLimits.Default);

            (await job.RunAsync(pending.Id, "test")).Should().BeFalse();

            var again = await InsertUploadAsync(db, tenant.Id, "Doomed", ExhaustiveInstanceDatasetUploadStatus.Pending,
                [1]);

            again.Guid.Should().NotBe(pending.Guid);

            await db.ExhaustiveInstanceDatasetUpload.Where(w => w.Id == again.Id).Set(s => s.Guid, pending.Guid)
                .UpdateAsync();

            (await db.ExhaustiveInstanceDatasetUpload.CountAsync(w => w.Guid == pending.Guid)).Should().Be(2);
        }

        public static IEnumerable<object[]> HostileFiles()
        {
            return new[]
            {
                "kind-undefined", "status-undefined", "name-empty", "name-too-long", "negative-size",
                "report-malformed", "duplicate-id", "file-orphan", "file-duplicate"
            }.Select(s => new object[] { s });
        }

        [Theory]
        [MemberData(nameof(HostileFiles))]
        public async Task AHostileFileIsRejectedWholeAndTheTargetIsLeftUntouchedAsync(string kind)
        {
            var (source, target, _, _) = await SeedAsync("Up6");
            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source, Options(true)));
            var payload = wrapper.Payload!;
            var uploads = payload.ExhaustiveInstanceDatasetUpload!.ToList();
            var files = payload.ExhaustiveInstanceDatasetUploadFile!.ToList();

            switch (kind)
            {
                case "kind-undefined":
                    uploads[0].DatasetKindId = (DatasetKind)99;
                    break;
                case "status-undefined":
                    uploads[0].StatusId = 99;
                    break;
                case "name-empty":
                    uploads[0].Name = " ";
                    break;
                case "name-too-long":
                    uploads[0].Name = new string('n', 257);
                    break;
                case "negative-size":
                    uploads[0].SizeBytes = -1;
                    break;
                case "report-malformed":
                    uploads[0].ReportJson = "{not json";
                    break;
                case "duplicate-id":
                    uploads[1].Id = uploads[0].Id;
                    break;
                case "file-orphan":
                    files[0].ExhaustiveInstanceDatasetUploadId = 987654321;
                    break;
                case "file-duplicate":
                    files[1].ExhaustiveInstanceDatasetUploadId = files[0].ExhaustiveInstanceDatasetUploadId;
                    break;
            }

            payload.ExhaustiveInstanceDatasetUpload = uploads;
            payload.ExhaustiveInstanceDatasetUploadFile = files;

            var exception = await Record.ExceptionAsync(() =>
                harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper)));

            exception.Should().BeOfType<InvalidPreservationFileException>();
            exception!.InnerException.Should().BeOfType<InvalidExhaustiveInstanceDatasetUploadPreservationException>();

            await using var db = fx.GetDbContext();

            (await db.ExhaustiveInstanceDatasetUpload.CountAsync(w => w.TenantRegistryId == target.Id)).Should()
                .Be(0);
        }
    }
}