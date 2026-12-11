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
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Dto.Repository.PreservationOperation;
using Jube.Dto.Repository.PreservationPackage;
using Jube.Service.Exceptions.Repository.PreservationOperation;
using Jube.Service.Query.PreservationOperation;
using Jube.Service.Reactivity;
using Jube.Service.Repository.Preservation;
using Jube.Service.Repository.PreservationOperation;
using Jube.Service.Repository.PreservationPackage;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PreservationOperationJobTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Secret = "preservation-operation-job-tests-secret";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly PreservationLimits limits = PreservationLimits.Default with
        {
            UploadChunkBytes = 1_048_576
        };

        private readonly PreservationHarness harness = new(fx);

        public Task InitializeAsync()
        {
            return SettleOtherOperationsAsync();
        }

        public Task DisposeAsync()
        {
            return SettleOtherOperationsAsync();
        }

        private async Task SettleOtherOperationsAsync()
        {
            await using var db = fx.GetDbContext();

            await db.GetTable<PreservationOperation>()
                .Where(w => w.CreatedUser.StartsWith(DatabaseFixture.Prefix) && w.StatusId < 3)
                .Set(s => s.StatusId, (byte)PreservationOperationStatus.Cancelled)
                .Set(s => s.ProtectedKey, (string?)null)
                .UpdateAsync();
        }

        private PreservationOperationJob Job(PreservationLimits? value = null)
        {
            return new PreservationOperationJob(fx.ConnectionString, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), value ?? limits, Secret);
        }

        private static async Task<PreservationPackageService> PackagesAsync(Data.Context.DbContext db,
            PreservationTenant tenant, PreservationLimits? value = null)
        {
            return (await PreservationPackageService.CreateAsync(db, tenant.UserName, TestLog.NoOp, localizers,
                new NullServiceChangeBus())).WithLimits(value ?? limits);
        }

        private static async Task<PreservationOperationService> OperationsAsync(Data.Context.DbContext db,
            PreservationTenant tenant, PreservationLimits? value = null)
        {
            return (await PreservationOperationService.CreateAsync(db, tenant.UserName, TestLog.NoOp, localizers,
                new NullServiceChangeBus())).With(value ?? limits, Secret);
        }

        private static PreservationPackageChunkDto Piece(int sequence, byte[] content)
        {
            return new PreservationPackageChunkDto
            {
                Sequence = sequence, Content = content, Sha256 = PreservationPackagePlan.Sha256Of(content)
            };
        }

        private async Task<Guid> UploadAsync(PreservationTenant tenant, byte[] bytes)
        {
            await using var db = fx.GetDbContext();
            var packages = await PackagesAsync(db, tenant);
            var package = await packages.CreateAsync(new PreservationPackageCreateDto
                { FileName = "x.jemp", SizeBytes = bytes.Length });

            for (var sequence = 0; sequence * limits.UploadChunkBytes < bytes.Length; sequence++)
            {
                await packages.AppendAsync(package.Guid, Piece(sequence,
                    [.. bytes.Skip(sequence * limits.UploadChunkBytes).Take(limits.UploadChunkBytes)]));
            }

            await packages.CompleteAsync(package.Guid);

            return package.Guid;
        }

        private async Task<(PreservationTenant Source, string ModelName, byte[] Package)> ExportedAsync(string label)
        {
            var source = await harness.CreateTenantAsync(label);
            var modelId = await harness.CreateModelAsync(source, label);
            var bytes = await harness.ExportAsync(source, PreservationHarness.ExportOptionsFor());
            await using var db = fx.GetDbContext();
            var name = await db.EntityAnalysisModel.Where(w => w.Id == modelId).Select(s => s.Name).FirstAsync();

            return (source, name, bytes);
        }

        private async Task<PreservationOperationDto> StartAsync(PreservationTenant tenant,
            PreservationOperationKind kind, Guid? package, string password = PreservationHarness.Password)
        {
            await using var db = fx.GetDbContext();

            return await (await OperationsAsync(db, tenant)).StartAsync(new PreservationOperationRequestDto
            {
                PreservationOperationKindId = kind, PackageGuid = package, Password = password,
                Export = kind == PreservationOperationKind.Export
                    ? PreservationHarness.ExportOptionsFor()
                    : null
            });
        }

        private async Task<PreservationOperation> RowAsync(Guid guid)
        {
            await using var db = fx.GetDbContext();

            return await db.GetTable<PreservationOperation>().SingleAsync(w => w.Guid == guid);
        }

        private async Task<PreservationPackageStatus> PackageStatusAsync(Guid guid)
        {
            await using var db = fx.GetDbContext();

            return (PreservationPackageStatus)await db.GetTable<PreservationPackage>().Where(w => w.Guid == guid)
                .Select(s => s.StatusId).SingleAsync();
        }

        private async Task<int> ModelsNamedAsync(PreservationTenant tenant, string name)
        {
            await using var db = fx.GetDbContext();

            return await db.EntityAnalysisModel.CountAsync(w =>
                w.TenantRegistryId == tenant.Id && w.Name == name && (w.Deleted ?? 0) == 0);
        }

        [Fact]
        public async Task AnUploadedPackageIsPreviewedAndImportedByTheJobAndThenEmptiedAsync()
        {
            var (_, modelName, bytes) = await ExportedAsync("JobImpS");
            var target = await harness.CreateTenantAsync("JobImpT");
            var package = await UploadAsync(target, bytes);

            var preview = await StartAsync(target, PreservationOperationKind.ImportPreview, package);
            (await Job().RunNextAsync("node")).Should().BeTrue();
            var previewed = await RowAsync(preview.Guid);

            previewed.StatusId.Should().Be((byte)PreservationOperationStatus.Succeeded);
            previewed.ProtectedKey.Should().BeNull();
            previewed.ResultJson.Should().NotBeNullOrEmpty().And.NotContain(PreservationHarness.Password);
            (await ModelsNamedAsync(target, modelName)).Should().Be(0);

            var import = await StartAsync(target, PreservationOperationKind.Import, package);
            (await Job().RunNextAsync("node")).Should().BeTrue();
            var imported = await RowAsync(import.Guid);

            imported.StatusId.Should().Be((byte)PreservationOperationStatus.Succeeded);
            imported.ProtectedKey.Should().BeNull();
            imported.ImportId.Should().NotBeNull();
            imported.OptionsJson.Should().NotContain(PreservationHarness.Password);
            (await ModelsNamedAsync(target, modelName)).Should().Be(1);

            (await PackageStatusAsync(package)).Should().Be(PreservationPackageStatus.Emptied);
        }

        [Fact]
        public async Task AWrongPasswordRejectsTheOperationClearsTheKeyAndKeepsThePackageAsync()
        {
            var (_, modelName, bytes) = await ExportedAsync("JobPwdS");
            var target = await harness.CreateTenantAsync("JobPwdT");
            var package = await UploadAsync(target, bytes);

            var operation = await StartAsync(target, PreservationOperationKind.Import, package, "not the password");
            await Job().RunNextAsync("node");
            var row = await RowAsync(operation.Guid);

            row.StatusId.Should().Be((byte)PreservationOperationStatus.Rejected);
            row.ProtectedKey.Should().BeNull();
            row.ResultJson.Should().Contain("InvalidFile").And.NotContain("not the password");
            (await ModelsNamedAsync(target, modelName)).Should().Be(0);
            await using var db = fx.GetDbContext();
            (await (await PackagesAsync(db, target)).GetAsync(package)).StatusId.Should()
                .Be(PreservationPackageStatus.Complete);
        }

        [Fact]
        public async Task AUserWhoLostThePermissionBeforeTheJobRanChangesNothingAsync()
        {
            var (_, modelName, bytes) = await ExportedAsync("JobPermS");
            var target = await harness.CreateTenantAsync("JobPermT");
            var package = await UploadAsync(target, bytes);
            var operation = await StartAsync(target, PreservationOperationKind.Import, package);

            await using (var db = fx.GetDbContext())
            {
                var roleId = await db.RoleRegistry.Where(r => r.Guid == target.RoleGuid).Select(r => r.Id)
                    .FirstAsync();
                await db.RoleRegistryPermission.Where(w => w.RoleRegistryId == roleId)
                    .Set(s => s.Deleted, (byte)1).UpdateAsync();
            }

            await Job().RunNextAsync("node");
            var row = await RowAsync(operation.Guid);

            row.StatusId.Should().Be((byte)PreservationOperationStatus.Rejected);
            row.ProtectedKey.Should().BeNull();
            (await ModelsNamedAsync(target, modelName)).Should().Be(0);
        }

        [Fact]
        public async Task ACancelledPendingOperationIsNeverRunAndCannotBeCancelledTwiceAsync()
        {
            var (_, modelName, bytes) = await ExportedAsync("JobCanS");
            var target = await harness.CreateTenantAsync("JobCanT");
            var package = await UploadAsync(target, bytes);
            var operation = await StartAsync(target, PreservationOperationKind.Import, package);
            await using var db = fx.GetDbContext();
            var service = await OperationsAsync(db, target);

            (await service.CancelAsync(operation.Guid)).StatusId.Should().Be(PreservationOperationStatus.Cancelled);

            (await Job().RunNextAsync("node")).Should().BeFalse();
            (await RowAsync(operation.Guid)).ProtectedKey.Should().BeNull();
            (await ModelsNamedAsync(target, modelName)).Should().Be(0);
            await Assert.ThrowsAsync<ConflictException>(() => service.CancelAsync(operation.Guid));

            var other = await harness.CreateTenantAsync("JobCanO");
            await Assert.ThrowsAsync<NotFoundException>(async () =>
                await (await OperationsAsync(db, other)).GetAsync(operation.Guid));
        }

        [Fact]
        public async Task TwoNodesClaimingAtOnceRunAnOperationOnceAsync()
        {
            var (_, modelName, bytes) = await ExportedAsync("JobTwoS");
            var target = await harness.CreateTenantAsync("JobTwoT");
            var package = await UploadAsync(target, bytes);
            await StartAsync(target, PreservationOperationKind.Import, package);

            var ran = await Task.WhenAll(Job().RunNextAsync("node-a"), Job().RunNextAsync("node-b"));

            ran.Count(r => r).Should().Be(1);
            (await ModelsNamedAsync(target, modelName)).Should().Be(1);
        }

        [Fact]
        public async Task ARunningOperationWithNoHeartbeatIsFailedAndNotRunAgainAsync()
        {
            var (_, modelName, bytes) = await ExportedAsync("JobStaS");
            var target = await harness.CreateTenantAsync("JobStaT");
            var package = await UploadAsync(target, bytes);
            var operation = await StartAsync(target, PreservationOperationKind.Import, package);

            await using (var db = fx.GetDbContext())
            {
                var longAgo = DateTime.UtcNow - PreservationOperationJob.StaleAfter - TimeSpan.FromHours(1);
                await db.GetTable<PreservationOperation>().Where(w => w.Guid == operation.Guid)
                    .Set(s => s.StatusId, (byte)PreservationOperationStatus.Running)
                    .Set(s => s.HeartbeatDate, longAgo)
                    .UpdateAsync();
            }

            (await Job().RunNextAsync("node")).Should().BeFalse();
            var row = await RowAsync(operation.Guid);

            row.StatusId.Should().Be((byte)PreservationOperationStatus.Failed);
            row.ProtectedKey.Should().BeNull();
            (await ModelsNamedAsync(target, modelName)).Should().Be(0);
        }

        [Fact]
        public async Task AnExportRunByTheJobIsDownloadedInPiecesAndImportsElsewhereAsync()
        {
            var source = await harness.CreateTenantAsync("JobExpS");
            var modelId = await harness.CreateModelAsync(source, "JobExpS");
            var operation = await StartAsync(source, PreservationOperationKind.Export, null);

            await Job().RunNextAsync("node");

            await using var db = fx.GetDbContext();
            var finished = await (await OperationsAsync(db, source)).GetAsync(operation.Guid);
            finished.StatusId.Should().Be(PreservationOperationStatus.Succeeded);
            (await RowAsync(operation.Guid)).ProtectedKey.Should().BeNull();

            var packages = await PackagesAsync(db, source);
            var held = (await packages.ListAsync()).Should().ContainSingle().Subject;
            using var assembled = new MemoryStream();

            for (var sequence = 0; assembled.Length < held.SizeBytes; sequence++)
            {
                var piece = await packages.GetChunkAsync(held.Guid, sequence);
                assembled.Write(piece.Content!);
            }

            var target = await harness.CreateTenantAsync("JobExpT");
            await harness.ImportAsync(target, assembled.ToArray());

            var name = await db.EntityAnalysisModel.Where(w => w.Id == modelId).Select(s => s.Name).FirstAsync();
            (await ModelsNamedAsync(target, name)).Should().Be(1);
        }

        [Fact]
        public async Task PiecesOutOfOrderOfTheWrongSizeOrWithAnotherHashAreRefusedAndARepeatIsAcceptedAsync()
        {
            var target = await harness.CreateTenantAsync("JobPiece");
            await using var db = fx.GetDbContext();
            var packages = await PackagesAsync(db, target);
            var first = new byte[limits.UploadChunkBytes];
            var last = new byte[10];
            Random.Shared.NextBytes(first);
            Random.Shared.NextBytes(last);
            var package = await packages.CreateAsync(new PreservationPackageCreateDto
                { FileName = "../../etc/x.jemp", SizeBytes = first.Length + last.Length });

            package.FileName.Should().NotContain("/");
            await Assert.ThrowsAnyAsync<Exception>(() => packages.AppendAsync(package.Guid, Piece(1, last)));
            await Assert.ThrowsAnyAsync<Exception>(() => packages.AppendAsync(package.Guid, Piece(0, last)));
            await Assert.ThrowsAnyAsync<Exception>(() => packages.AppendAsync(package.Guid,
                new PreservationPackageChunkDto { Sequence = 0, Content = first, Sha256 = new string('0', 64) }));
            await Assert.ThrowsAnyAsync<Exception>(() => packages.CompleteAsync(package.Guid));

            (await packages.AppendAsync(package.Guid, Piece(0, first))).StatusId.Should()
                .Be(PreservationPackageStatus.Receiving);
            (await packages.AppendAsync(package.Guid, Piece(0, first))).StatusId.Should()
                .Be(PreservationPackageStatus.Receiving);
            var different = (byte[])first.Clone();
            different[0] ^= 0xFF;
            await Assert.ThrowsAnyAsync<Exception>(() => packages.AppendAsync(package.Guid, Piece(0, different)));

            await packages.AppendAsync(package.Guid, Piece(1, last));
            (await packages.CompleteAsync(package.Guid)).StatusId.Should().Be(PreservationPackageStatus.Complete);
            await Assert.ThrowsAnyAsync<Exception>(() => packages.AppendAsync(package.Guid, Piece(2, last)));
            await Assert.ThrowsAnyAsync<Exception>(() => packages.GetChunkAsync(package.Guid, 0));

            var other = await harness.CreateTenantAsync("JobPieceO");
            var foreign = await PackagesAsync(db, other);
            await Assert.ThrowsAnyAsync<Exception>(() => foreign.GetAsync(package.Guid));
            await Assert.ThrowsAnyAsync<Exception>(() => foreign.DeleteAsync(package.Guid));
        }

        [Fact]
        public async Task PackagesHeldAndOperationsQueuedAreLimitedPerTenantAsync()
        {
            var target = await harness.CreateTenantAsync("JobQuota");
            await using var db = fx.GetDbContext();
            var tight = limits with { MaximumPackagesHeld = 1, MaximumOperationsQueued = 1 };
            var packages = await PackagesAsync(db, target, tight);
            await packages.CreateAsync(new PreservationPackageCreateDto { FileName = "a.jemp", SizeBytes = 10 });

            await Assert.ThrowsAnyAsync<Exception>(() => packages.CreateAsync(new PreservationPackageCreateDto
                { FileName = "b.jemp", SizeBytes = 10 }));

            var operations = await OperationsAsync(db, target, limits with { MaximumOperationsQueued = 1 });
            var export = new PreservationOperationRequestDto
            {
                PreservationOperationKindId = PreservationOperationKind.Export,
                Password = PreservationHarness.Password, Export = PreservationHarness.ExportOptionsFor()
            };
            await operations.StartAsync(export);

            await Assert.ThrowsAsync<ConflictException>(() => operations.StartAsync(export));
        }

        [Fact]
        public async Task AnExpiredPackageIsEmptiedByTheSweepUnlessAQueuedOperationNeedsItAsync()
        {
            var (_, _, bytes) = await ExportedAsync("JobSwpS");
            var target = await harness.CreateTenantAsync("JobSwpT");
            var unused = await UploadAsync(target, bytes);
            var needed = await UploadAsync(target, bytes);
            await StartAsync(target, PreservationOperationKind.ImportPreview, needed);

            await using var db = fx.GetDbContext();
            await db.GetTable<PreservationPackage>().Where(w => w.Guid == unused || w.Guid == needed)
                .Set(s => s.ExpiryDate, DateTime.UtcNow.AddHours(-1)).UpdateAsync();

            await Job().RunNextAsync("node");

            (await PackageStatusAsync(unused)).Should().Be(PreservationPackageStatus.Emptied);
            (await PackageStatusAsync(needed)).Should().NotBe(PreservationPackageStatus.Emptied);
        }
    }
}
