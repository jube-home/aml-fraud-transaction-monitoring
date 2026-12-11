/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Data.Context;
using Jube.Data.Query;
using Jube.Data.Query.GetEntityApprovalSubjectByEntityIdQuery;
using Jube.Data.Query.GetModelApprovalRequirementsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityApproval;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.EntityApproval
{
    public sealed class ApprovalProcessService
    {
        public const string BusinessKeyPrefix = "approval:";

        private static readonly int[] permissions =
            [EntityApprovalService.AllowApprovalPermission, EntityApprovalService.ViewPendingApprovalsPermission];

        private readonly ApprovalRequirements approvalRequirements;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ApprovalProcessService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ApprovalRequirements approvalRequirements)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.approvalRequirements = approvalRequirements;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static string BusinessKey(EntityApprovalKind kind, int entityId, int version)
        {
            return $"{BusinessKeyPrefix}{(int)kind}:{entityId}:{version}";
        }

        public static async Task<ApprovalProcessService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, ApprovalRequirements approvalRequirements,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ApprovalProcessService(dbContext, userName, tenant, permissionValidation, log,
                approvalRequirements);
        }

        public async Task<EntityApprovalProcessStartedDto> StartAsync(
            EntityApprovalKind kind, int entityId, int version, CancellationToken token = default)
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException("The permission needed to send a change to its approval is not held.",
                    permissions);
            }

            var subject = await new GetEntityApprovalSubjectByEntityIdQuery(dbContext, tenantRegistryId)
                              .ExecuteAsync(kind, entityId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException($"{kind} {entityId} was not found in this tenant.");

            if (subject.Version != version)
            {
                throw new ConflictException(
                    $"{subject.Name} is at version {subject.Version}; send that version, not version {version}.");
            }

            var guid = (await new EntityAnalysisModelRepository(dbContext, tenantRegistryId)
                .GetByIdAsync(subject.ModelId, token).ConfigureAwait(false))?.Guid ?? Guid.Empty;

            var binding = guid == Guid.Empty
                ? null
                : await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                    .GetByEntityAsync((short)ProcessBindingEntityKind.Model, guid,
                        EntityApprovalService.ApprovalDecision, token).ConfigureAwait(false);

            if (binding is not { Enabled: true })
            {
                throw new ConflictException("No approval process is switched on for this model.");
            }

            var engine = ProcessServiceRegistry.Engine;
            var mapper = ProcessServiceRegistry.TenantMapper;

            if (engine is null || mapper is null)
            {
                throw new ConflictException(
                    "The process engine is not available, so the change cannot be sent to its approval process. " +
                    "Nothing has been changed.");
            }

            var key = BusinessKey(kind, entityId, version);

            var required = (await new GetModelApprovalRequirementsQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(subject.ModelId, approvalRequirements, token).ConfigureAwait(false)).For(kind);

            var started = await new ProcessStarter(dbContext, tenantRegistryId, engine, mapper).StartAsync(
                new StartProcessCommand(binding.DefinitionKey, key, key, new Dictionary<string, object?>
                {
                    ["approvalKind"] = (int)kind,
                    ["approvalKindName"] = kind.ToString(),
                    ["entityId"] = entityId,
                    ["version"] = version,
                    ["modelId"] = subject.ModelId,
                    ["maker"] = subject.MakerUser,
                    ["requester"] = userName,
                    ["requiredApprovers"] = Math.Max(binding.RequiredApprovers, required)
                }, userName, null), token).ConfigureAwait(false);

            log.Info($"ApprovalProcess.Start: {kind} {entityId} version {version} sent to '{binding.DefinitionKey}' " +
                     $"by {userName} (instance {started.InstanceId}).");

            return new EntityApprovalProcessStartedDto
            {
                InstanceId = started.InstanceId,
                AlreadyStarted = started.AlreadyStarted,
                DefinitionKey = binding.DefinitionKey
            };
        }
    }
}
