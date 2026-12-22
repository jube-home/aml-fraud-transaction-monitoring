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

using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.SanctionEntryImport;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.SanctionEntryImport;
using Jube.Service.Observability;
using Jube.Service.Query.JobAwait;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.SanctionEntryImport
{
    public sealed class SanctionEntryImportService
    {
        private const int MaxListTake = 500;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly SanctionEntryImportRepository imports;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private SanctionEntryImportService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            imports = new SanctionEntryImportRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<SanctionEntryImportService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<SanctionEntryImportService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(SanctionEntrySourceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("SanctionEntryImport.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[SanctionEntrySourceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"SanctionEntryImport.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[SanctionEntrySourceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new SanctionEntryImportService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the loads of sanctions lists, newest first: files uploaded for import and lists " +
                     "downloaded by the sanctions loader, each with its status and how many entries were " +
                     "inserted, revived, left unchanged, removed and rejected. Landlord only.")]
        [ServiceOperation("SanctionEntryImportList", OperationKind.Read, Idempotent = true)]
        public async Task<List<SanctionEntryImportDto>> ListAsync(
            [Description("Only loads into this sanctions source. Omit for every source.")]
            int? sanctionEntrySourceId = null,
            [Description("The most loads to return, newest first; clamped to 500.")]
            int take = 50,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntryImport", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("SanctionEntryImport.List");

                var rows = await imports.GetOrderByIdDescAsync(sanctionEntrySourceId,
                    Math.Clamp(take, 1, MaxListTake), token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(SanctionEntryImportMapper.ToDto)];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"SanctionEntryImport.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one load of a sanctions list: its status and its counts. An uploaded file is " +
                     "imported in the background, so to wait for it pass waitSeconds: the call then answers when " +
                     "the import has Succeeded or Failed or when the wait is over, whichever is first, and there " +
                     "is no need to read it again and again. An import returned Pending or Running is still in " +
                     "progress, not failed. Landlord only.")]
        [ServiceOperation("SanctionEntryImportGet", OperationKind.Read, Idempotent = true)]
        public async Task<SanctionEntryImportDto> GetAsync(
            [Description("The guid of the import, as returned when the file was uploaded or by the list.")]
            Guid guid,
            [Description("How many seconds to wait for the import to end before answering; 0, the default, answers " +
                         "at once. At most 150.")]
            int waitSeconds = 0,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("SanctionEntryImport", "Get", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("SanctionEntryImport.Get");

                var import = await JobAwaiter.WaitAsync(read => imports.GetByGuidAsync(guid, read),
                    waited => waited is null || waited.StatusId is null
                        or (short)SanctionEntryImportStatus.Succeeded or (short)SanctionEntryImportStatus.Failed,
                    waitSeconds, token).ConfigureAwait(false);

                return import is null
                    ? throw new NotFoundException(strings[SanctionEntrySourceResources.ImportNotFound])
                    : SanctionEntryImportMapper.ToDto(import);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"SanctionEntryImport.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[SanctionEntrySourceResources.PermissionDenied], permissions);
        }
    }
}