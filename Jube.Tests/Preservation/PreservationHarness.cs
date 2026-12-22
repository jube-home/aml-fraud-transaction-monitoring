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
using System.Threading;
using System.Threading.Tasks;
using Jube.Cryptography;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Repository.Preservation;
using Jube.Dto.Repository.PreservationSnapshot;
using Jube.Preservation.Models;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Preservation;
using Jube.Service.Repository.PreservationSnapshot;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using MessagePack;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Jube.Test.Preservation
{
    internal sealed record PreservationTenant(int Id, string UserName, string RoleName, Guid RoleGuid);

    internal sealed class PreservationHarness(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        public const string Password = "correct horse";
        public DatabaseFixture Fixture { get; } = fx;

        public static MessagePackSerializerOptions Lz4 { get; } =
            MessagePackSerializerOptions.Standard.WithCompression(MessagePackCompression.Lz4BlockArray);

        public async Task<PreservationTenant> CreateTenantAsync(string label, bool withUser = true)
        {
            await using var dbContext = Fixture.GetDbContext();
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Pa{label}T{suffix}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var roleGuid = Guid.NewGuid();
            var roleName = $"{DatabaseFixture.Prefix}Pa{label}R{suffix}";

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid,
                Name = roleName,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantId,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(),
                PermissionSpecificationId = 38,
                RoleRegistryId = roleId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var userName = $"{DatabaseFixture.Prefix}Pa{label}U{suffix}";

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1,
                PasswordLocked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            if (withUser)
            {
                await dbContext.InsertAsync(new UserInTenant
                    { User = userName, TenantRegistryId = tenantId });
            }

            return new PreservationTenant(tenantId, userName, roleName, roleGuid);
        }

        public async Task<string> AddUserAsync(PreservationTenant tenant, string label, Guid roleGuid)
        {
            await using var dbContext = Fixture.GetDbContext();
            var userName = $"{DatabaseFixture.Prefix}Pa{label}U{Guid.NewGuid().ToString("N")[..8]}";

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1,
                PasswordLocked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenant.Id });

            return userName;
        }

        public async Task<List<string>> UsersOnRoleAsync(PreservationTenant tenant, string roleName)
        {
            await using var dbContext = Fixture.GetDbContext();

            var roleGuids = await dbContext.RoleRegistry
                .Where(w => w.TenantRegistryId == tenant.Id && w.Name == roleName && (w.Deleted ?? 0) == 0)
                .Select(s => s.Guid).ToListAsync();

            return await dbContext.UserRegistry
                .Where(w => roleGuids.Contains(w.RoleRegistryGuid) && (w.Deleted ?? 0) == 0)
                .Select(s => s.Name!).ToListAsync();
        }

        public async Task<int> CreateModelAsync(PreservationTenant tenant, string tag)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}{tag}M{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenant.Id,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });
        }

        public static PreservationImportExportOptionsDto ExportOptionsFor(bool exhaustive = false,
            bool advancedAnalytics = true,
            bool roles = false, bool trainingDetail = false, bool uploadContent = false, bool datasetRows = false)
        {
            return new PreservationImportExportOptionsDto
            {
                Password = Password,
                Exhaustive = exhaustive,
                Lists = false,
                Dictionaries = false,
                Visualisations = false,
                AdvancedAnalytics = advancedAnalytics,
                Roles = roles,
                ExhaustiveTrainingDetail = trainingDetail,
                DatasetUploadContent = uploadContent,
                ExhaustiveDatasetRows = datasetRows
            };
        }

        public async Task<byte[]> ExportAsync(PreservationTenant tenant, PreservationImportExportOptionsDto options)
        {
            await using var dbContext = Fixture.GetApplicationDbContext();
            var service = await BuildServiceAsync(dbContext, tenant.UserName);

            return (await ExportStoredAsync(service, options)).EncryptedBytes;
        }

        public static async Task<PreservationExportDto> ExportStoredAsync(PreservationService service,
            PreservationImportExportOptionsDto options, CancellationToken token = default)
        {
            var header = JempAesEncryption.CreateHeader();
            var key = JempAesEncryption.DeriveKey(options.Password ?? string.Empty, header);

            return (await service.ExportStoredAsync(options, key, header, token)).Export;
        }

        public async Task<PreservationImportResultDto> ImportAsync(PreservationTenant tenant, byte[] bytes,
            IServiceChangeBus? bus = null,
            bool skipInvalidProcessDefinitions = false, ILog? auditLog = null,
            CancellationToken token = default)
        {
            await using var dbContext = Fixture.GetApplicationDbContext();
            var service = await BuildServiceAsync(dbContext, tenant.UserName, bus, auditLog);
            await using var stream = new MemoryStream(bytes);

            return await service.ImportAsync([new PreservationImportFileDto { FileName = "x.jemp", Content = stream }],
                Password, skipInvalidProcessDefinitions, token);
        }

        public async Task<PreservationImportPreviewDto> PreviewAsync(PreservationTenant tenant, byte[] bytes,
            bool skipInvalidProcessDefinitions = false)
        {
            await using var dbContext = Fixture.GetApplicationDbContext();
            var service = await BuildServiceAsync(dbContext, tenant.UserName);
            await using var stream = new MemoryStream(bytes);

            return await service.ImportPreviewAsync(
                [new PreservationImportFileDto { FileName = "x.jemp", Content = stream }], Password,
                skipInvalidProcessDefinitions);
        }

        public async Task<string> SnapshotBodyAsync(PreservationTenant tenant, PreservationSnapshotRequestDto request)
        {
            await using var dbContext = Fixture.GetApplicationDbContext();

            var service = await PreservationSnapshotService.CreateAsync(dbContext, tenant.UserName, TestLog.NoOp,
                localizers, new NullServiceChangeBus());

            var snapshot = await service.CreateAsync(request);

            return await service.GetBodyAsync(snapshot.Id);
        }

        public static Task<PreservationSnapshotService> BuildSnapshotServiceAsync(DbContext dbContext,
            string userName, ILog? auditLog = null)
        {
            return PreservationSnapshotService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        public static Task<PreservationService> BuildServiceAsync(DbContext dbContext, string userName,
            IServiceChangeBus? bus = null, ILog? auditLog = null)
        {
            return PreservationService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                bus ?? new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        public static async Task<string> LiveJsonAsync(DbContext dbContext, string userName,
            bool exhaustive = true, bool lists = true, bool dictionaries = true, bool visualisations = true,
            bool roles = false, bool advancedAnalytics = false)
        {
            var library = new Jube.Preservation.Preservation(dbContext, userName);

            var payload = await library.LivePayloadAsync(new ExportOptions
            {
                Exhaustive = exhaustive,
                Lists = lists,
                Dictionaries = dictionaries,
                Visualisations = visualisations,
                Roles = roles,
                AdvancedAnalytics = advancedAnalytics
            });

            return Jube.Preservation.Preservation.PayloadJson(payload);
        }

        public static Wrapper Decrypt(byte[] encrypted)
        {
            return MessagePackSerializer.Deserialize<Wrapper>(new JempAesEncryption(Password).Decrypt(encrypted),
                Lz4);
        }

        public static byte[] Encrypt(Wrapper wrapper)
        {
            return new JempAesEncryption(Password).Encrypt(MessagePackSerializer.Serialize(wrapper, Lz4));
        }

        public static byte[] DecryptToBytes(byte[] encrypted)
        {
            return new JempAesEncryption(Password).Decrypt(encrypted);
        }
    }
}