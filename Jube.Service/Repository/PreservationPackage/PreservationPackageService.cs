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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.PreservationPackage;
using Jube.Resources;
using Jube.Service.Exceptions;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Exceptions.Repository.PreservationPackage;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Preservation;
using Jube.Service.Repository.PreservationPackage.Models;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;
using PackageRow = Jube.Data.Poco.PreservationPackage;
using NotFoundException = Jube.Service.Exceptions.Repository.PreservationPackage.NotFoundException;

namespace Jube.Service.Repository.PreservationPackage
{
    public sealed class PreservationPackageService
    {
        private static readonly int[] permissions = [38];

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly PreservationPackageChunkRepository chunks;
        private readonly PreservationPackageRepository packages;
        private PreservationLimits limits = PreservationLimits.Default;

        private PreservationPackageService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            chunks = new PreservationPackageChunkRepository(dbContext);
            packages = new PreservationPackageRepository(dbContext);
        }

        public static Task<PreservationPackageService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<PreservationPackageService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(PreservationResources));

            var tenant = string.IsNullOrWhiteSpace(userName)
                ? null
                : await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                    .ConfigureAwait(false);

            if (tenant is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"PreservationPackage.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[PreservationResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName!, log, token)
                .ConfigureAwait(false);

            return new PreservationPackageService(dbContext, userName!, tenant.Value, permissionValidation, log,
                auditLog,
                serviceChangeBus, strings);
        }

        public async Task<PreservationPackageDto> CreateAsync(PreservationPackageCreateDto model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationPackage", "Create", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationPackage.Create");

                if (model.SizeBytes < 1)
                {
                    throw new InvalidPackageRequestException(strings[PreservationResources.NoFileSupplied]);
                }

                if (model.SizeBytes > limits.MaximumPackageBytes)
                {
                    throw new PackageTooLargeException(strings[PreservationResources.PackageTooLarge]);
                }

                if (await packages.CountHeldAsync(tenantRegistryId, token).ConfigureAwait(false)
                    >= limits.MaximumPackagesHeld)
                {
                    throw new ConflictException(strings[PreservationResources.PackageQuotaFull], "PackageQuotaFull");
                }

                var row = await packages.InsertAsync(new PackageRow
                {
                    TenantRegistryId = tenantRegistryId,
                    PreservationPackageSourceId = (byte)PreservationPackageSource.Upload,
                    StatusId = (byte)PreservationPackageStatus.Receiving,
                    FileName = PreservationPackagePlan.FileName(model.FileName),
                    SizeBytes = model.SizeBytes,
                    ChunkBytes = limits.UploadChunkBytes,
                    ChunkCount = PreservationPackagePlan.ChunkCount(model.SizeBytes, limits.UploadChunkBytes),
                    CreatedUser = userName,
                    ExpiryDate = DateTime.UtcNow + limits.PackageRetention
                }, token).ConfigureAwait(false);

                op.Entity(row.Id);
                op.Created();

                return PreservationPackageMapper.ToDto(row);
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationPackage.Create"))
            {
                throw;
            }
        }

        public async Task<PreservationPackageDto> AppendAsync(Guid guid, PreservationPackageChunkDto model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationPackage", "Append", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationPackage.Append");

                var package = await OwnedAsync(guid, token).ConfigureAwait(false);

                if (package.PreservationPackageSourceId != (byte)PreservationPackageSource.Upload
                    || package.ExpiryDate <= DateTime.UtcNow)
                {
                    throw WrongState();
                }

                var content = model.Content ?? [];

                if (content.Length > package.ChunkBytes)
                {
                    throw new PackageTooLargeException(strings[PreservationResources.PackageTooLarge]);
                }

                var sha256 = PreservationPackagePlan.Sha256Of(content);

                if (!string.Equals(sha256, model.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(strings[PreservationResources.PackageChunkHash], "ChunkHash");
                }

                var stored = model.Sequence == package.ReceivedChunks - 1
                    ? await chunks.GetSha256Async(package.Id, model.Sequence, token).ConfigureAwait(false)
                    : null;

                var acceptance = PreservationPackagePlan.Accept(model.Sequence, package.ReceivedChunks, sha256, stored);

                if (acceptance == PreservationChunkAcceptance.Repeat)
                {
                    return PreservationPackageMapper.ToDto(package);
                }

                if (package.StatusId != (byte)PreservationPackageStatus.Receiving)
                {
                    throw WrongState();
                }

                if (acceptance == PreservationChunkAcceptance.OutOfSequence)
                {
                    throw OutOfSequence();
                }

                if (content.Length == 0 || content.Length !=
                    PreservationPackagePlan.ChunkLength(package.SizeBytes, package.ChunkBytes, model.Sequence))
                {
                    throw new ConflictException(strings[PreservationResources.PackageChunkSize], "ChunkSize");
                }

                if (!await new PreservationPackageStore(dbContext)
                        .AppendAsync(package.Id, model.Sequence, content, sha256, token).ConfigureAwait(false))
                {
                    throw OutOfSequence();
                }

                op.Entity(package.Id);
                op.Updated();

                return PreservationPackageMapper.ToDto(await OwnedAsync(guid, token).ConfigureAwait(false));
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationPackage.Append"))
            {
                throw;
            }
        }

        public async Task<PreservationPackageDto> CompleteAsync(Guid guid, CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationPackage", "Complete", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationPackage.Complete");

                var package = await OwnedAsync(guid, token).ConfigureAwait(false);

                if (package.StatusId == (byte)PreservationPackageStatus.Complete)
                {
                    return PreservationPackageMapper.ToDto(package);
                }

                if (package.ReceivedChunks != package.ChunkCount || package.ReceivedBytes != package.SizeBytes
                                                                 || await packages
                                                                     .UpdateReceivingToCompleteAsync(package.Id, token)
                                                                     .ConfigureAwait(false) == 0)
                {
                    throw WrongState();
                }

                op.Entity(package.Id);
                op.Updated();

                return PreservationPackageMapper.ToDto(await OwnedAsync(guid, token).ConfigureAwait(false));
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationPackage.Complete"))
            {
                throw;
            }
        }

        public async Task<PreservationPackageDto> GetAsync(Guid guid, CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationPackage", "Get", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationPackage.Get");

                return PreservationPackageMapper.ToDto(await OwnedAsync(guid, token).ConfigureAwait(false));
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationPackage.Get"))
            {
                throw;
            }
        }

        public async Task<PreservationPackageChunkDto> GetChunkAsync(Guid guid, int sequence,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationPackage", "GetChunk", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationPackage.GetChunk");

                var package = await OwnedAsync(guid, token).ConfigureAwait(false);

                if (package.PreservationPackageSourceId != (byte)PreservationPackageSource.Export
                    || package.StatusId != (byte)PreservationPackageStatus.Complete)
                {
                    throw NotFound();
                }

                var row = await chunks.GetByPreservationPackageIdAndSequenceAsync(package.Id, sequence, token)
                    .ConfigureAwait(false) ?? throw NotFound();

                return new PreservationPackageChunkDto
                {
                    Sequence = row.Sequence, Content = row.Content, Sha256 = row.Sha256
                };
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationPackage.GetChunk"))
            {
                throw;
            }
        }

        public async Task<List<PreservationPackageDto>> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationPackage", "List", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationPackage.List");

                var rows = await packages.GetHeldByUserAsync(tenantRegistryId, userName, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(PreservationPackageMapper.ToDto)];
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationPackage.List"))
            {
                throw;
            }
        }

        public async Task<PreservationPackageDto> DeleteAsync(Guid guid, CancellationToken token = default)
        {
            using var op = OperationScope.Start("PreservationPackage", "Delete", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("PreservationPackage.Delete");

                var package = await OwnedAsync(guid, token).ConfigureAwait(false);

                if (await new PreservationOperationRepository(dbContext)
                        .ExistsPendingOrRunningForPackageAsync(package.Id, token).ConfigureAwait(false))
                {
                    throw new ConflictException(strings[PreservationResources.PackageInUse], "PackageInUse");
                }

                await new PreservationPackageStore(dbContext).EmptyAsync(package.Id, userName, token)
                    .ConfigureAwait(false);

                op.Entity(package.Id);
                op.Deleted();

                package.StatusId = (byte)PreservationPackageStatus.Emptied;

                return PreservationPackageMapper.ToDto(package);
            }
            catch (Exception ex) when (Outcome(op, ex, "PreservationPackage.Delete"))
            {
                throw;
            }
        }

        public PreservationPackageService WithLimits(PreservationLimits value)
        {
            limits = value;

            return this;
        }

        private async Task<PackageRow> OwnedAsync(Guid guid, CancellationToken token)
        {
            var package = await packages.GetByGuidAsync(guid, tenantRegistryId, userName, token).ConfigureAwait(false);

            return package is null || package.StatusId == (byte)PreservationPackageStatus.Emptied
                ? throw NotFound()
                : package;
        }

        private NotFoundException NotFound()
        {
            return new NotFoundException(strings[PreservationResources.PackageNotFound]);
        }

        private ConflictException WrongState()
        {
            return new ConflictException(strings[PreservationResources.PackageWrongState], "PackageWrongState");
        }

        private ConflictException OutOfSequence()
        {
            return new ConflictException(strings[PreservationResources.PackageSequence], "ChunkSequence");
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[PreservationResources.PermissionDenied], permissions);
        }

        private bool Outcome(OperationScope op, Exception ex, string operation)
        {
            switch (ex)
            {
                case ForbiddenException:
                    op.Outcome("forbidden");
                    break;
                case OperationCanceledException:
                    op.Outcome("cancelled");
                    break;
                case NotFoundException:
                    op.Outcome("notfound");
                    break;
                case ServiceException service:
                    op.Outcome(service.Code);
                    break;
                default:
                    op.Error(ex);
                    log.Error($"{operation}: unexpected failure user={userName}", ex);
                    break;
            }

            return false;
        }
    }
}