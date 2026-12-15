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
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetProcessVisibleCaseIdsQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessDecisionLog;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessDecisionLog
{
    public sealed class ProcessDecisionLogService
    {
        public const int ViewPermission = 1;
        public const int MaximumListed = 200;
        public const int MaximumKeyCharacters = 100;

        private static readonly int[] permissions = [ViewPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessDecisionLogService(DbContext dbContext, string userName, int tenantRegistryId,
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
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<ProcessDecisionLogService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessDecisionLogService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessDecisionLogResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessDecisionLog.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessDecisionLogResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessDecisionLog.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessDecisionLogResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessDecisionLogService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation,
                log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the decision table evaluations recorded for a case: the inputs, the outputs and " +
                     "the rules that matched. Use it to explain why a process decided as it did.")]
        [ServiceOperation("ProcessDecisionLogList", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessDecisionLogDto>> ListAsync(
            [Description("Numeric identifier of the case.")]
            int caseId,
            [Description("Optional numeric id of a process instance to narrow to.")]
            long? processInstanceId,
            [Description("Optional key of one decision definition to narrow to.")]
            string? decisionKey,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessDecisionLog", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessDecisionLog.List", permissions);

                var key = string.IsNullOrWhiteSpace(decisionKey) ? null : decisionKey.Trim();

                if (key is { Length: > MaximumKeyCharacters })
                {
                    throw Invalid("DecisionKey", ProcessDecisionLogResources.DecisionKeyMaxLength,
                        "DecisionKeyMaximumLength", MaximumKeyCharacters);
                }

                if (!(await new GetProcessVisibleCaseIdsQuery(dbContext, tenantRegistryId, userName)
                        .ExecuteAsync([caseId], token).ConfigureAwait(false)).Contains(caseId))
                {
                    throw new NotFoundException(strings[ProcessDecisionLogResources.CaseNotFound]);
                }

                var rows = await new ProcessDecisionLogRepository(dbContext, tenantRegistryId)
                    .ListByCaseIdAsync(caseId, processInstanceId, key!, MaximumListed, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return ProcessDecisionLogMapper.ToDto(rows);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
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
                log.Error($"ProcessDecisionLog.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[ProcessDecisionLogResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn(
                    $"ProcessDecisionLog: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}