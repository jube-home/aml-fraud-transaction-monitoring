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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Analytics.Datasets.Models;
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.ExhaustiveInstanceDataset;
using Jube.Dto.Options;
using Jube.Service.Exceptions.ExhaustiveInstanceDataset;
using Jube.Service.Exceptions.ExhaustiveSearchInstance;
using Jube.Service.Query.ExhaustiveInstanceDatasetUpload;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ExhaustiveInstanceDataset;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan.Models;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.ExhaustiveInstanceDataset
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ExhaustiveInstanceDatasetUploadTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const byte Pending = (byte)ExhaustiveInstanceDatasetUploadStatus.Pending;
        private const byte Running = (byte)ExhaustiveInstanceDatasetUploadStatus.Running;
        private const byte Succeeded = (byte)ExhaustiveInstanceDatasetUploadStatus.Succeeded;
        private const byte Rejected = (byte)ExhaustiveInstanceDatasetUploadStatus.Rejected;
        private const byte Failed = (byte)ExhaustiveInstanceDatasetUploadStatus.Failed;
        private const string SmallCsv = "Amount,Score,Fraud\n1,2,0\n3,4,1\n5,6,0\n7,8,1\n";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<Guid> createdUploads = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();

            var datasetIds = await db.ExhaustiveInstanceDatasetUpload
                .Where(w => createdUploads.Contains(w.Guid) && w.DatasetId != null)
                .Select(s => s.DatasetId!.Value).ToListAsync();

            await db.ExhaustiveInstanceCsvRow.Where(w => datasetIds.Contains(w.DatasetId)).DeleteAsync();
            await db.ExhaustiveInstanceCsv.Where(w => datasetIds.Contains(w.Id)).DeleteAsync();

            foreach (var guid in createdUploads)
            {
                await DatasetUploads.RemoveAsync(guid);
            }
        }

        private static string Name(string label)
        {
            return $"{DatabaseFixture.Prefix}Up{label}{Guid.NewGuid():N}"[..40];
        }

        private static MemoryStream Body(string text)
        {
            return new MemoryStream(Encoding.UTF8.GetBytes(text));
        }

        private static Task<ExhaustiveInstanceDatasetService> BuildAsync(DbContext db, string? user,
            DatasetLimits? limits = null)
        {
            return ExhaustiveInstanceDatasetService.CreateAsync(db, user, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), limits ?? DatasetLimits.Default, TestLog.NoOp);
        }

        private ExhaustiveInstanceDatasetUploadJob Job(DatasetLimits? limits = null)
        {
            return new ExhaustiveInstanceDatasetUploadJob(fx.ConnectionString, TestLog.NoOp,
                limits ?? DatasetLimits.Default);
        }

        private async Task<ExhaustiveInstanceDatasetUploadDto> QueueAsync(ExhaustiveInstanceDatasetService service,
            string? csv = null, string? name = null)
        {
            var upload = await service.UploadCsvAsync(name ?? Name("Q"), "sample.csv", "text/csv",
                Body(csv ?? SmallCsv));

            createdUploads.Add(upload.Guid);

            return upload;
        }

        private static Task<ExhaustiveInstanceDatasetUpload> RowAsync(DbContext db, Guid guid)
        {
            return db.ExhaustiveInstanceDatasetUpload.FirstAsync(w => w.Guid == guid);
        }

        private static async Task<int> HeldBytesAsync(DbContext db, int uploadId)
        {
            return (await db.ExhaustiveInstanceDatasetUploadFile
                .FirstAsync(w => w.ExhaustiveInstanceDatasetUploadId == uploadId)).Content.Length;
        }

        [Fact]
        public async Task AnUploadTheScanRefusesIsNotStoredOrQueuedAsync()
        {
            await using var db = fx.GetDbContext();
            var before = await db.ExhaustiveInstanceDatasetUpload.CountAsync();

            var rejecting = (await BuildAsync(db, fx.Seed.UserWithPermission)).WithUploadScanGate(
                new DelegateUploadScanGate((_, _) => UploadScanOutcome.Infected), localizers);
            var tooLarge = (await BuildAsync(db, fx.Seed.UserWithPermission)).WithUploadScanGate(
                new DelegateUploadScanGate((_, _) => UploadScanOutcome.TooLarge), localizers);

            (await Assert.ThrowsAsync<UploadRejectedException>(() =>
                    rejecting.UploadCsvAsync(Name("Scan"), "sample.csv", "text/csv", Body(SmallCsv))))
                .Message.Should().Be("The file was rejected by the malware scan.");
            await Assert.ThrowsAsync<UploadTooLargeException>(() =>
                tooLarge.UploadJsonAsync(Name("Scan"), "pasted", "[{\"a\":1}]"));

            (await db.ExhaustiveInstanceDatasetUpload.CountAsync()).Should().Be(before);

            var gate = new DelegateUploadScanGate();
            var allowing = (await BuildAsync(db, fx.Seed.UserWithPermission)).WithUploadScanGate(gate, localizers);

            (await QueueAsync(allowing)).StatusId.Should().Be(Pending);
            gate.Requests.Single().Subject.Extension.Should().Be(".csv");
        }

        [Fact]
        public async Task AnUploadIsStoredAndQueuedAndNoDatasetExistsYetAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var datasetsBefore = await db.ExhaustiveInstanceCsv.CountAsync();
            var name = Name("Queued");

            var upload = await QueueAsync(service, name: name);

            upload.StatusId.Should().Be(Pending);
            upload.Guid.Should().NotBe(Guid.Empty);
            upload.Kind.Should().Be("Csv");
            upload.Name.Should().Be(name);
            upload.Source.Should().Be("sample.csv");
            upload.SizeBytes.Should().Be(SmallCsv.Length);
            upload.DatasetId.Should().BeNull();

            var row = await RowAsync(db, upload.Guid);

            row.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            (await HeldBytesAsync(db, row.Id)).Should().Be(SmallCsv.Length);
            (await db.ExhaustiveInstanceCsv.CountAsync()).Should().Be(datasetsBefore);

            (await JobWakeSignal.WaitAsync(JobWakeNames.ExhaustiveInstanceDatasetUpload,
                TimeSpan.FromMilliseconds(10), CancellationToken.None)).Should().BeTrue();

            (await service.GetUploadAsync(upload.Guid))!.StatusId.Should().Be(Pending);
        }

        [Fact]
        public async Task TheJobReadsAQueuedUploadIntoADatasetAwaitingItsMappingAndEmptiesTheHeldBytesAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var upload = await QueueAsync(service);
            var row = await RowAsync(db, upload.Guid);

            (await Job().RunAsync(row.Id, "test")).Should().BeTrue();

            var read = (await service.GetUploadAsync(upload.Guid))!;

            read.StatusId.Should().Be(Succeeded);
            read.DatasetId.Should().NotBeNull();
            read.Errors.Should().BeEmpty();
            read.EndDate.Should().NotBeNull();
            (await HeldBytesAsync(db, row.Id)).Should().Be(0);

            var dataset = (await service.GetByIdAsync(DatasetKind.Csv, read.DatasetId!.Value))!;

            dataset.StatusId.Should().Be(0);
            dataset.Name.Should().Be(upload.Name);
            dataset.FileName.Should().Be("sample.csv");
            dataset.RowCount.Should().Be(4);
            dataset.ColumnCount.Should().Be(3);
            dataset.CreatedUser.Should().Be(fx.Seed.UserWithPermission);

            (await db.ExhaustiveInstanceCsvRow.CountAsync(w => w.DatasetId == dataset.Id)).Should().Be(4);
            (await Job().RunAsync(row.Id, "test")).Should().BeFalse();
        }

        [Fact]
        public async Task AnUploadWhoseContentFailsValidationEndsRejectedWithItsErrorsAndStoresNoDatasetAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var datasetsBefore = await db.ExhaustiveInstanceCsv.CountAsync();
            var rowsBefore = await db.ExhaustiveInstanceCsvRow.CountAsync();
            var upload = await QueueAsync(service, "A,B\n1,2\n3\n4,5\n");
            var row = await RowAsync(db, upload.Guid);

            await Job().RunAsync(row.Id, "test");

            var read = (await service.GetUploadAsync(upload.Guid))!;

            read.StatusId.Should().Be(Rejected);
            read.DatasetId.Should().BeNull();
            read.Errors.Should().ContainSingle().Which.Code.Should().Be("RaggedRow");
            read.Errors[0].Message.Should().NotBeNullOrWhiteSpace();
            (await HeldBytesAsync(db, row.Id)).Should().Be(0);
            (await db.ExhaustiveInstanceCsv.CountAsync()).Should().Be(datasetsBefore);
            (await db.ExhaustiveInstanceCsvRow.CountAsync()).Should().Be(rowsBefore);
        }

        [Fact]
        public async Task ReadingAnUploadWithAWaitAnswersWhenTheJobHasFinishedItAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var upload = await QueueAsync(service);
            var row = await RowAsync(db, upload.Guid);

            var reading = Task.Run(async () =>
            {
                await Task.Delay(700);
                await Job().RunAsync(row.Id, "test");
            });

            var read = (await service.GetUploadAsync(upload.Guid, 30))!;

            await reading;
            read.StatusId.Should().Be(Succeeded);
            (await service.GetUploadAsync(Guid.NewGuid(), 30)).Should().BeNull();
        }

        [Fact]
        public async Task AnUploadIsRefusedWhenItIsTooLargeOrItsNameIsAlreadyQueuedAsync()
        {
            await using var db = fx.GetDbContext();

            var tight = await BuildAsync(db, fx.Seed.UserWithPermission,
                DatasetLimits.Default with { MaxBytes = 10 });

            await FluentActions.Awaiting(() => tight.UploadCsvAsync(Name("Big"), "a.csv", "text/csv",
                Body(SmallCsv))).Should().ThrowAsync<UploadTooLargeException>();

            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var first = await QueueAsync(service);

            await FluentActions.Awaiting(() => service.UploadCsvAsync(first.Name!.ToUpperInvariant(), "a.csv",
                "text/csv", Body(SmallCsv))).Should().ThrowAsync<UploadRejectedException>();

            (await db.ExhaustiveInstanceDatasetUpload.CountAsync(w => w.Name.ToLower() == first.Name!.ToLower()))
                .Should().Be(1);
        }

        [Fact]
        public async Task AnUploadIsRefusedWhileTheTenantAlreadyHasTheMostAllowedWaitingAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);

            var tenant = (await RowAsync(db, (await QueueAsync(service)).Guid)).TenantRegistryId;

            var most = await WaitingAsync() + 1;

            var limited = await BuildAsync(db, fx.Seed.UserWithPermission,
                DatasetLimits.Default with { MaxQueuedUploads = most });

            (await QueueAsync(limited)).StatusId.Should().Be(Pending);

            await FluentActions.Awaiting(() => limited.UploadCsvAsync(Name("Over"), "a.csv", "text/csv",
                Body(SmallCsv))).Should().ThrowAsync<UploadQueueFullException>();

            (await WaitingAsync()).Should().Be(most);

            var raised = await BuildAsync(db, fx.Seed.UserWithPermission,
                DatasetLimits.Default with { MaxQueuedUploads = most + 1 });

            (await QueueAsync(raised)).StatusId.Should().Be(Pending);

            var other = await BuildAsync(db, fx.Seed.UserTenantB);

            (await QueueAsync(other)).StatusId.Should().Be(Pending);

            return;

            Task<int> WaitingAsync() =>
                db.ExhaustiveInstanceDatasetUpload.CountAsync(w =>
                    w.TenantRegistryId == tenant && (w.StatusId == Pending || w.StatusId == Running));
        }

        [Fact]
        public async Task AnUploadIsReadOnlyByItsOwnTenantAndOnlyWithThePermissionAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var upload = await QueueAsync(service);

            var other = await BuildAsync(db, fx.Seed.UserTenantB);

            (await other.GetUploadAsync(upload.Guid)).Should().BeNull();

            var refused = await BuildAsync(db, fx.Seed.UserWithoutPermission);

            await FluentActions.Awaiting(() => refused.GetUploadAsync(upload.Guid)).Should()
                .ThrowAsync<ForbiddenException>();
        }

        [Fact]
        public async Task ARunningUploadWhoseNodeWentQuietIsFailedAsStaleAndTheNextOneIsReadAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var stale = await RowAsync(db, (await QueueAsync(service)).Guid);
            var next = await QueueAsync(service);

            await db.ExhaustiveInstanceDatasetUpload.Where(w => w.Id == stale.Id)
                .Set(s => s.StatusId, Running)
                .Set(s => s.ClaimedBy, "gone-node")
                .Set(s => s.HeartbeatDate,
                    DateTime.UtcNow - ExhaustiveInstanceDatasetUploadJob.StaleAfter - TimeSpan.FromMinutes(1))
                .UpdateAsync();

            (await Job().RunNextAsync("test")).Should().BeTrue();

            var failed = (await service.GetUploadAsync(stale.Guid))!;

            failed.StatusId.Should().Be(Failed);
            failed.ErrorMessage.Should().Be(ExhaustiveInstanceDatasetUploadJob.StaleError);
            (await HeldBytesAsync(db, stale.Id)).Should().Be(0);
            (await service.GetUploadAsync(next.Guid))!.StatusId.Should().Be(Succeeded);
        }

        [Fact]
        public async Task AReadingStoppedByShutdownGoesBackToPendingWithNothingStoredAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var rowsBefore = await db.ExhaustiveInstanceCsvRow.CountAsync();
            var builder = new StringBuilder("A,B\n");

            for (var i = 0; i < 300000; i++)
            {
                builder.Append(i).Append(',').Append(i % 5).Append('\n');
            }

            var csv = builder.ToString();
            var upload = await QueueAsync(service, csv);
            var row = await RowAsync(db, upload.Guid);

            using var stopped = new CancellationTokenSource();
            var reading = Job().RunAsync(row.Id, "test", stopped.Token);

            var until = DateTime.UtcNow.AddSeconds(60);

            for (var current = row;
                 DateTime.UtcNow < until && (current.StatusId == Pending
                                             || (current.StatusId == Running
                                                 && current.HeartbeatDate == current.StartDate));
                 current = await RowAsync(db, upload.Guid))
            {
                // ReSharper disable once MethodSupportsCancellation
                await Task.Delay(20);
            }

            await stopped.CancelAsync();

#pragma warning disable VSTHRD003
            await FluentActions.Awaiting(() => reading).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003

            var after = await RowAsync(db, upload.Guid);

            after.StatusId.Should().Be(Pending);
            after.ClaimedBy.Should().BeNull();
            (await HeldBytesAsync(db, row.Id)).Should().Be(csv.Length);
            // ReSharper disable once MethodSupportsCancellation
            (await db.ExhaustiveInstanceCsvRow.CountAsync()).Should().Be(rowsBefore);
        }

        [Fact]
        public async Task ADatasetTakesANumberedNameWhenItsNameWasTakenWhileItWaitedAsync()
        {
            await using var db = fx.GetDbContext();
            var service = await BuildAsync(db, fx.Seed.UserWithPermission);
            var upload = await QueueAsync(service);
            var row = await RowAsync(db, upload.Guid);

            var taken = await db.InsertWithInt32IdentityAsync(new ExhaustiveInstanceCsv
            {
                Guid = Guid.NewGuid(), TenantRegistryId = row.TenantRegistryId, Name = upload.Name, Deleted = 0
            });

            try
            {
                await Job().RunAsync(row.Id, "test");

                var read = (await service.GetUploadAsync(upload.Guid))!;

                read.StatusId.Should().Be(Succeeded);
                read.Name.Should().Be(upload.Name + " (2)");

                (await service.GetByIdAsync(DatasetKind.Csv, read.DatasetId!.Value))!.Name.Should()
                    .Be(upload.Name + " (2)");
            }
            finally
            {
                await db.ExhaustiveInstanceCsv.Where(w => w.Id == taken).DeleteAsync();
            }
        }
    }
}