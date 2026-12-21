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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Query.InboundQueue;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using CaseExceptions = Jube.Service.Exceptions.Repository.Case;
using Jube.Data.Query.GetTransactionInboundQueueDepthQuery;
using Jube.Data.Query.GetDeadTransactionInboundQueueQuery;
using Jube.Data.Query.ExistsDeadTransactionInboundQueueByIdQuery;

namespace Jube.Service.Query.InboundQueue
{
    public sealed class InboundQueueAdminService
    {
        public const int ModelPermission = 6;
        public const int MaximumDead = 200;
        private static readonly int[] permissions = [ModelPermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;

        private InboundQueueAdminService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<InboundQueueAdminService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new CaseExceptions.NotAuthenticatedException("Not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false);

            if (tenant is null)
            {
                throw new CaseExceptions.NotAuthenticatedException("Not authenticated.");
            }

            var validation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new InboundQueueAdminService(dbContext, userName, tenant.Value, validation, log,
                LogManager.GetLogger("Jube.Audit"), serviceChangeBus);
        }

        private void Ensure()
        {
            if (!permissionValidation.Validate(permissions))
            {
                throw new CaseExceptions.ForbiddenException("Permission denied.", permissions);
            }
        }

        [Description("Counts the transactions in the inbound queue by state: waiting (including those delayed " +
                     "for a retry), being processed by an engine node, and dead.")]
        [ServiceOperation("InboundQueueAdminGetDepth", OperationKind.Read, Idempotent = true)]
        public async Task<InboundQueueDepthDto> DepthAsync(CancellationToken token = default)
        {
            Ensure();

            var depth = await new GetTransactionInboundQueueDepthQuery(dbContext, tenantRegistryId).ExecuteAsync(token)
                .ConfigureAwait(false);

            return new InboundQueueDepthDto
                { Pending = depth.Pending, Processing = depth.Processing, Dead = depth.Dead };
        }

        [Description("Lists the queued transactions that gave up after the maximum attempts and wait for an " +
                     "operator, with the model, the attempts made and a short reason. The payload is never " +
                     "returned.")]
        [ServiceOperation("InboundQueueAdminListDead", OperationKind.Read, Idempotent = true)]
        public async Task<List<InboundQueueDeadDto>> ListDeadAsync(CancellationToken token = default)
        {
            Ensure();

            return
            [
                .. (await new GetDeadTransactionInboundQueueQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(MaximumDead, token).ConfigureAwait(false))
                .Select(r => new InboundQueueDeadDto
                {
                    Id = r.Id,
                    EntityAnalysisModelGuid = r.EntityAnalysisModelGuid,
                    Attempts = r.Attempts,
                    LastError = SafeLastError(r.LastError),
                    EnqueuedBy = r.EnqueuedBy,
                    CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(r.CreatedDate, DateTimeKind.Utc))
                })
            ];
        }

        private static readonly HashSet<string> knownReasons = new(StringComparer.Ordinal)
        {
            "ModelNotFound", "ModelNotStarted", "NoResponse", "Cancelled",
            "Gave up after the node stopped while processing it."
        };

        internal static string? SafeLastError(string? stored)
        {
            if (string.IsNullOrEmpty(stored) || knownReasons.Contains(stored))
            {
                return stored;
            }

            return stored.StartsWith("Exception", StringComparison.Ordinal) ? "Exception" : "Failed";
        }

        [Description("Puts one dead queued transaction back in the queue to be tried again. Requeuing a row " +
                     "that is no longer dead is refused.")]
        [ServiceOperation("InboundQueueAdminRequeue", OperationKind.Write, Idempotent = true)]
        public Task RequeueAsync(
            [Description("Numeric identifier of the dead row, from InboundQueueListDead.")]
            long id,
            CancellationToken token = default) => ActAsync("Requeue", id, (repository,
            row) => repository.RequeueDeadAsync(row, token), token);

        [Description("Permanently discards one dead queued transaction, which is then never processed. This " +
                     "cannot be undone.")]
        [ServiceOperation("InboundQueueAdminDelete", OperationKind.Delete, Destructive = true)]
        public Task DeleteAsync([Description("Numeric identifier of the dead row, from InboundQueueListDead.")] long id,
            CancellationToken token = default) => ActAsync("Delete", id,
            (repository, row) => repository.DeleteDeadAsync(row, token), token);

        private async Task ActAsync(string operation, long id,
            Func<TransactionInboundQueueRepository, long, Task<int>> action, CancellationToken token)
        {
            using var op = OperationScope.Start("InboundQueue", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                Ensure();

                var repository = new TransactionInboundQueueRepository(dbContext);
                var inTenant = await new ExistsDeadTransactionInboundQueueByIdQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(id, token)
                    .ConfigureAwait(false);

                if (!inTenant || await action(repository, id).ConfigureAwait(false) == 0)
                {
                    throw new CaseExceptions.NotFoundException("The dead row was not found.");
                }

                op.Entity((int)id);
                op.Updated();
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }
    }
}