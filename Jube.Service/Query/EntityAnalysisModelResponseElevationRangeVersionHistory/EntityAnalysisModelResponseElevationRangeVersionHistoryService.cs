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
using Jube.Service.Query.Interfaces;
using System.ComponentModel;
using Jube.Dto.EntityAnalysisModelResponseElevationRange;
using Jube.Service.Agent.Models;
using Jube.Service.Query.VersionHistory;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.EntityAnalysisModelResponseElevationRangeVersionHistory
{
    public sealed class EntityAnalysisModelResponseElevationRangeVersionHistoryService : IVersionHistoryService<
        EntityAnalysisModelResponseElevationRangeVersionHistoryService,
        EntityAnalysisModelResponseElevationRangeVersion>
    {
        private static readonly int[] permissions = [17];
        private static readonly IReadOnlySet<string> exposedFields =
            VersionHistoryProjection.ExposedFields(typeof(EntityAnalysisModelResponseElevationRangeDto), typeof(EntityAnalysisModelResponseElevationRangeVersion));

        private readonly GetEntityVersionHistoryQuery<EntityAnalysisModelResponseElevationRangeVersion> query;
        private readonly EntityAnalysisModelResponseElevationRangeRepository parentRepository;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly IStringLocalizer strings;
        private readonly string userName;

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        private EntityAnalysisModelResponseElevationRangeVersionHistoryService(DbContext dbContext, string userName,
            int tenantRegistryId, PermissionValidation permissionValidation, ILog log, IStringLocalizer strings)
        {
            this.userName = userName;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.strings = strings;

            query = new GetEntityVersionHistoryQuery<EntityAnalysisModelResponseElevationRangeVersion>(dbContext,
                nameof(EntityAnalysisModelResponseElevationRangeVersion.EntityAnalysisModelResponseElevationRangeId));

            parentRepository = new EntityAnalysisModelResponseElevationRangeRepository(dbContext, tenantRegistryId);
        }

        public static Task<EntityAnalysisModelResponseElevationRangeVersionHistoryService> CreateAsync(
            DbContext dbContext,
            string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, CancellationToken token = default)
        {
            return CreateInternalAsync(dbContext, userName, log, stringLocalizerFactory, token);
        }

        private static async Task<EntityAnalysisModelResponseElevationRangeVersionHistoryService> CreateInternalAsync(
            DbContext dbContext, string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            CancellationToken token)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityVersionHistoryResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        "EntityAnalysisModelResponseElevationRangeVersionHistory.Create: no authenticated user; refusing.");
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
                        $"EntityAnalysisModelResponseElevationRangeVersionHistory.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityVersionHistoryResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelResponseElevationRangeVersionHistoryService(dbContext, userName,
                resolvedTenantRegistryId.Value, permissionValidation, log, strings);
        }

        public async Task<EntityAnalysisModelResponseElevationRangeVersion?> GetByIdAsync(int id,
            CancellationToken token = default)
        {
            EnsurePermitted("EntityAnalysisModelResponseElevationRangeVersionHistory.GetById");
            var version = await query.ByIdAsync(id, token).ConfigureAwait(false);

            return await IsOwnedAsync(version, token).ConfigureAwait(false) ? version : null;
        }

        public async Task<List<EntityAnalysisModelResponseElevationRangeVersion>> GetByParentIdAsync(int parentId,
            CancellationToken token = default)
        {
            EnsurePermitted("EntityAnalysisModelResponseElevationRangeVersionHistory.GetByParentId");

            if (!await IsParentOwnedAsync(parentId, token).ConfigureAwait(false))
            {
                return [];
            }

            return await query.ByParentIdAsync(parentId, token).ConfigureAwait(false);
        }

        public async Task<List<EntityAnalysisModelResponseElevationRangeVersion>> GetByDateRangeAsync(int parentId,
            DateTime from,
            DateTime to,
            CancellationToken token = default)
        {
            EnsurePermitted("EntityAnalysisModelResponseElevationRangeVersionHistory.GetByDateRange");

            if (!await IsParentOwnedAsync(parentId, token).ConfigureAwait(false))
            {
                return [];
            }

            return await query.ByDateRangeAsync(parentId, from, to, token).ConfigureAwait(false);
        }

        public async Task<EntityAnalysisModelResponseElevationRangeVersion?> GetByIdAndDateRangeAsync(int id,
            DateTime from,
            DateTime to, CancellationToken token = default)
        {
            EnsurePermitted("EntityAnalysisModelResponseElevationRangeVersionHistory.GetByIdAndDateRange");
            var version = await query.ByIdAndDateRangeAsync(id, from, to, token).ConfigureAwait(false);

            return await IsOwnedAsync(version, token).ConfigureAwait(false) ? version : null;
        }

        public async Task<EntityAnalysisModelResponseElevationRangeVersion?> GetLatestAsync(int parentId,
            CancellationToken token = default)
        {
            EnsurePermitted("EntityAnalysisModelResponseElevationRangeVersionHistory.GetLatest");

            if (!await IsParentOwnedAsync(parentId, token).ConfigureAwait(false))
            {
                return null;
            }

            return await query.LatestAsync(parentId, token).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<VersionFieldChange>> CompareAsync(int fromId, int toId,
            CancellationToken token = default)
        {
            EnsurePermitted("EntityAnalysisModelResponseElevationRangeVersionHistory.Compare");
            var from = await query.ByIdAsync(fromId, token).ConfigureAwait(false);
            var to = await query.ByIdAsync(toId, token).ConfigureAwait(false);

            if (!await IsOwnedAsync(from, token).ConfigureAwait(false))
            {
                from = null;
            }

            if (!await IsOwnedAsync(to, token).ConfigureAwait(false))
            {
                to = null;
            }

            return VersionDiff.Compare(from, to);
        }

        [Description("Lists the saved versions of one Response Elevation Range in the caller's tenant, newest first and capped at "
                     + "the newest 200, one row per version with the Response Elevation Range's settings as they stood when it was "
                     + "saved, the version number, who saved it and when. Use it to see what a Response Elevation Range used to say "
                     + "or who changed it; the current Response Elevation Range is read with its own Get. Returns an empty list when "
                     + "the Response Elevation Range does not exist or is not in the caller's tenant. Fields the Response Elevation Range page does not "
                     + "show, such as stored secrets, are left out.")]
        [ServiceOperation("EntityAnalysisModelResponseElevationRangeListVersions", OperationKind.Read, Idempotent = true)]
        public async Task<List<Dictionary<string, object?>>> ListVersionsAsync(
            [Description("Numeric identifier of the Response Elevation Range whose versions are wanted, the Response Elevation Range itself and not one "
                         + "of its versions.")]
            int parentId,
            CancellationToken token = default)
        {
            var rows = await GetByParentIdAsync(parentId, token).ConfigureAwait(false);

            return VersionHistoryProjection.ProjectNewest(rows, exposedFields);
        }

        private async Task<bool> IsOwnedAsync(EntityAnalysisModelResponseElevationRangeVersion? version,
            CancellationToken token)
        {
            if (version is null)
            {
                return false;
            }

            var parentId = query.ParentIdOf(version);

            return parentId.HasValue && await IsParentOwnedAsync(parentId.Value, token).ConfigureAwait(false);
        }

        private async Task<bool> IsParentOwnedAsync(int parentId, CancellationToken token)
        {
            return await parentRepository.GetByIdAsync(parentId, token).ConfigureAwait(false) is not null;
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

            throw new ForbiddenException(strings[EntityVersionHistoryResources.PermissionDenied], permissions);
        }
    }
}