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
using Jube.Data.Poco;
using Jube.Data.Query;
using Jube.Data.Query.GetEntityVersionHistoryQuery;
using Jube.Data.Repository;
using Jube.Resources;
using Jube.Service.Exceptions.Query.EntityVersionHistory;
using System.ComponentModel;
using Jube.Dto.Repository.TenantRegistry;
using Jube.Service.Agent.Models;
using Jube.Service.Query.Interfaces;
using Jube.Service.Query.VersionHistory;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.TenantRegistryVersionHistory
{
    public sealed class
        TenantRegistryVersionHistoryService : IVersionHistoryService<TenantRegistryVersionHistoryService,
        TenantRegistryVersion>
    {
        private static readonly IReadOnlySet<string> exposedFields =
            VersionHistoryProjection.ExposedFields(typeof(TenantRegistryDto), typeof(TenantRegistryVersion));

        private readonly GetEntityVersionHistoryQuery<TenantRegistryVersion> query;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly IStringLocalizer strings;
        private readonly string userName;

        public static IReadOnlyList<int> RequiredPermissions => [];
        public static bool RequiresLandlord => true;

        private TenantRegistryVersionHistoryService(DbContext dbContext, string userName,
            PermissionValidation permissionValidation, ILog log, IStringLocalizer strings)
        {
            this.userName = userName;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.strings = strings;

            query = new GetEntityVersionHistoryQuery<TenantRegistryVersion>(dbContext,
                nameof(TenantRegistryVersion.TenantRegistryId));
        }

        public static Task<TenantRegistryVersionHistoryService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, CancellationToken token = default)
        {
            return CreateInternalAsync(dbContext, userName, log, stringLocalizerFactory, token);
        }

        private static async Task<TenantRegistryVersionHistoryService> CreateInternalAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory, CancellationToken token)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityVersionHistoryResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("TenantRegistryVersionHistory.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityVersionHistoryResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"TenantRegistryVersionHistory.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityVersionHistoryResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new TenantRegistryVersionHistoryService(dbContext, userName, permissionValidation, log, strings);
        }

        public async Task<TenantRegistryVersion?> GetByIdAsync(int id, CancellationToken token = default)
        {
            EnsureLandlord("TenantRegistryVersionHistory.GetById");
            var version = await query.ByIdAsync(id, token).ConfigureAwait(false);

            return version;
        }

        public Task<List<TenantRegistryVersion>> GetByParentIdAsync(int parentId, CancellationToken token = default)
        {
            EnsureLandlord("TenantRegistryVersionHistory.GetByParentId");

            return query.ByParentIdAsync(parentId, token);
        }

        public Task<List<TenantRegistryVersion>> GetByDateRangeAsync(int parentId, DateTime from, DateTime to,
            CancellationToken token = default)
        {
            EnsureLandlord("TenantRegistryVersionHistory.GetByDateRange");

            return query.ByDateRangeAsync(parentId, from, to, token);
        }

        public async Task<TenantRegistryVersion?> GetByIdAndDateRangeAsync(int id, DateTime from, DateTime to,
            CancellationToken token = default)
        {
            EnsureLandlord("TenantRegistryVersionHistory.GetByIdAndDateRange");
            var version = await query.ByIdAndDateRangeAsync(id, from, to, token).ConfigureAwait(false);

            return version;
        }

        public async Task<TenantRegistryVersion?> GetLatestAsync(int parentId, CancellationToken token = default)
        {
            EnsureLandlord("TenantRegistryVersionHistory.GetLatest");
            var version = await query.LatestAsync(parentId, token).ConfigureAwait(false);

            return version;
        }

        public Task<IReadOnlyList<VersionFieldChange>> CompareAsync(int fromId, int toId,
            CancellationToken token = default)
        {
            EnsureLandlord("TenantRegistryVersionHistory.Compare");

            return query.CompareAsync(fromId, toId, token);
        }

        [Description("Lists the saved versions of one Tenant, newest first and capped at the newest 200, one row "
                     + "per version with the Tenant's settings as they stood when it was saved, the version number, "
                     + "who saved it and when. Landlord only. Use it to see what a Tenant used to say or who changed "
                     + "it; the current Tenant is read with its own Get. Returns an empty list when the Tenant does "
                     + "not exist. Fields the Tenant page does not show are left out.")]
        [ServiceOperation("TenantRegistryListVersions", OperationKind.Read, Idempotent = true)]
        public async Task<List<Dictionary<string, object?>>> ListVersionsAsync(
            [Description("Numeric identifier of the Tenant whose versions are wanted, the Tenant itself and not one "
                         + "of its versions.")]
            int parentId,
            CancellationToken token = default)
        {
            var rows = await GetByParentIdAsync(parentId, token).ConfigureAwait(false);

            return VersionHistoryProjection.ProjectNewest(rows, exposedFields);
        }

        private void EnsureLandlord(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (caller's tenant is not Landlord) user={userName}");
            }

            throw new ForbiddenException(strings[EntityVersionHistoryResources.PermissionDenied], []);
        }
    }
}