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
using Jube.Data.Query.GetProcessCaseScopeQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessDecisionLog;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Security;
using log4net;
using Newtonsoft.Json;

namespace Jube.Service.Repository.ProcessDecisionLog
{
    public sealed class ProcessDecisionLogService
    {
        public const int ViewPermission = 1;
        public const int MaximumListed = 200;
        public const int MaximumKeyCharacters = 100;

        private static readonly int[] permissions = [ViewPermission];

        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessDecisionLogService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<ProcessDecisionLogService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessDecisionLogService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false));
        }

        public async Task<List<ProcessDecisionLogDto>> ListAsync(
            int caseId, long? processInstanceId, string? decisionKey, CancellationToken token = default)
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException("The permission needed to see cases is not held.", permissions);
            }

            var key = string.IsNullOrWhiteSpace(decisionKey) ? null : decisionKey.Trim();

            if (key is { Length: > MaximumKeyCharacters })
            {
                throw new ValidationException($"DecisionKey must be at most {MaximumKeyCharacters} characters.");
            }

            if (!(await new GetProcessCaseScopeQuery(dbContext, tenantRegistryId, userName)
                    .VisibleIdsAsync([caseId], token).ConfigureAwait(false)).Contains(caseId))
            {
                throw new NotFoundException("There is no such case.");
            }

            var rows = await new ProcessDecisionLogRepository(dbContext, tenantRegistryId)
                .ListForCaseAsync(caseId, processInstanceId, key!, MaximumListed, token).ConfigureAwait(false);

            return [.. rows.Select(r => new ProcessDecisionLogDto
            {
                Id = r.Id,
                CaseId = r.CaseId,
                ProcessInstanceId = r.ProcessInstanceId,
                StepKey = r.StepKey,
                DecisionKey = r.DecisionKey,
                DefinitionVersion = r.DefinitionVersion,
                Inputs = Parse<ProcessDecisionLogInputDto>(r.InputsJson),
                Outputs = Parse<ProcessDecisionLogOutputDto>(r.OutputsJson),
                MatchedRuleIds = Parse<string>(r.MatchedRuleIdsJson),
                EvaluatedUser = r.EvaluatedUser,
                EvaluatedDate = r.EvaluatedDate,
                EngineHistoryOutstanding = r.EngineDecisionInstanceId is not null && r.EngineDeletedDate is null
            })];
        }

        private static List<T> Parse<T>(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<List<T>>(json) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }
    }
}
