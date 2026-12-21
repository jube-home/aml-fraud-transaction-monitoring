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
using Jube.Data.Query.GetEntityAnalysisModelNumericRequestXPathNamesQuery;
using Jube.Data.Repository;
using Jube.Dto.Query.EntityAnalysisModelNumericRequestXPathNames;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.EntityAnalysisModelNumericRequestXPathNames;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.EntityAnalysisModelNumericRequestXPathNames
{
    using DataQuery =
        GetEntityAnalysisModelNumericRequestXPathNamesQuery;

    public sealed class EntityAnalysisModelNumericRequestXPathNamesService
    {
        private static readonly int[] permissions = [11, 17, 4, 12];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly DataQuery query;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private EntityAnalysisModelNumericRequestXPathNamesService(DbContext dbContext,
            string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            query = new DataQuery(dbContext, userName);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<EntityAnalysisModelNumericRequestXPathNamesService> CreateAsync(
            DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<EntityAnalysisModelNumericRequestXPathNamesService>
            CreateAsync(DbContext dbContext,
                string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
                IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var strings =
                stringLocalizerFactory.Create(
                    typeof(EntityAnalysisModelNumericRequestXPathNamesResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        "EntityAnalysisModelNumericRequestXPathNames.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[
                    EntityAnalysisModelNumericRequestXPathNamesResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"EntityAnalysisModelNumericRequestXPathNames.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[
                    EntityAnalysisModelNumericRequestXPathNamesResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelNumericRequestXPathNamesService(dbContext,
                userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the active Integer and Float request XPath fields of an Entity Analysis Model, " +
                     "ordered by name: the fields a Case Workflow can name as its Value field. Read-only and " +
                     "scoped to the caller's tenant; a model belonging to another tenant yields an empty list.")]
        [ServiceOperation("EntityAnalysisModelNumericRequestXPathNamesGet",
            OperationKind.Read, Idempotent = true)]
        public async Task<List<EntityAnalysisModelNumericRequestXPathNamesDto>> GetAsync(
            [Description("Identifier of the Entity Analysis Model whose fields are listed.")]
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(
                "EntityAnalysisModelNumericRequestXPathNames", "Get", userName,
                tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelNumericRequestXPathNames.Get: entry user={userName} entityAnalysisModelId={entityAnalysisModelId}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelNumericRequestXPathNames.Get");

                var ownedByTenant = await dbContext.EntityAnalysisModel
                    .AnyAsync(w => w.Id == entityAnalysisModelId && w.TenantRegistryId == tenantRegistryId
                                                                 && (w.Deleted == 0 || w.Deleted == null), token)
                    .ConfigureAwait(false);

                if (!ownedByTenant)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelNumericRequestXPathNames.Get: model {entityAnalysisModelId} not in tenant of user={userName}; returning empty.");
                    }

                    op.Rows(0);

                    return [];
                }

                var dtos = EntityAnalysisModelNumericRequestXPathNamesMapper.ToDto(
                    await query.ExecuteAsync(entityAnalysisModelId, token).ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"EntityAnalysisModelNumericRequestXPathNames.Get: {dtos.Count} rows user={userName}");
                }

                return dtos;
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

                log.Error(
                    $"EntityAnalysisModelNumericRequestXPathNames.Get: unexpected failure user={userName}",
                    ex);

                throw;
            }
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

            throw new ForbiddenException(
                strings[
                    EntityAnalysisModelNumericRequestXPathNamesResources.PermissionDenied],
                permissions);
        }
    }
}