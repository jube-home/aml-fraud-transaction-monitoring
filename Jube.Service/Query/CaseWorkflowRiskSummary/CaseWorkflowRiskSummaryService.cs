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
using Jube.CaseRisk;
using Jube.CaseRisk.Models;
using Jube.Data.Context;
using Jube.Data.Query.GetAccessibleCaseWorkflowsQuery;
using Jube.Data.Query.GetCaseWorkflowStatusOutcomeIdsQuery;
using Jube.Data.Repository;
using Jube.Dto.Query.CaseWorkflowRiskSummary;
using Jube.Engine.CaseRisk;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.CaseWorkflowRiskSummary;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.CaseWorkflowRiskSummary
{
    public sealed class CaseWorkflowRiskSummaryService
    {
        public const int CasePermission = 1;
        public const int WorkflowPermission = 18;

        private static readonly int[] permissions = [CasePermission, WorkflowPermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly CaseRiskSettings defaults;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;

        private CaseWorkflowRiskSummaryService(DbContext dbContext, string userName, int tenantRegistryId,
            CaseRiskSettings defaults, PermissionValidation permissionValidation, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.defaults = defaults;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseWorkflowRiskSummaryService> CreateAsync(DbContext dbContext, string? userName,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, CaseRiskSettingsReader.Read(dynamicEnvironment), log,
                stringLocalizerFactory, serviceChangeBus, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseWorkflowRiskSummaryService> CreateAsync(DbContext dbContext, string? userName,
            CaseRiskSettings defaults, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseWorkflowRiskSummaryResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException(strings[CaseWorkflowRiskSummaryResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException(strings[CaseWorkflowRiskSummaryResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseWorkflowRiskSummaryService(dbContext, userName, resolvedTenantRegistryId.Value, defaults,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Returns, for one Case Workflow, whether its statuses let case risk learn (a workflow needs " +
                     "a status recording a confirmed outcome and one recording a not confirmed outcome) and each " +
                     "ranking setting with the value in force and whether it is the environment default.")]
        [ServiceOperation("CaseWorkflowRiskSummaryGet", OperationKind.Read, Idempotent = true)]
        public async Task<CaseWorkflowRiskSummaryDto> GetAsync(
            [Description("Guid of the Case Workflow.")]
            Guid caseWorkflowGuid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowRiskSummary", "Get", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                if (!permissionValidation.Validate(permissions))
                {
                    throw new ForbiddenException(strings[CaseWorkflowRiskSummaryResources.PermissionDenied],
                        permissions);
                }

                var workflow = await new CaseWorkflowRepository(dbContext, tenantRegistryId)
                                   .GetByGuidAsync(caseWorkflowGuid, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(strings[CaseWorkflowRiskSummaryResources.NotFound]);

                if (!permissionValidation.Validate([WorkflowPermission])
                    && (await new GetAccessibleCaseWorkflowsQuery(dbContext, userName, tenantRegistryId)
                        .ExecuteAsync(token).ConfigureAwait(false)).All(w => w.Guid != caseWorkflowGuid))
                {
                    throw new NotFoundException(strings[CaseWorkflowRiskSummaryResources.NotFound]);
                }

                var outcomes = await new GetCaseWorkflowStatusOutcomeIdsQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, caseWorkflowGuid, token).ConfigureAwait(false);

                var settings = CaseRiskSettingsResolver.Effective(defaults, new CaseRiskOverrides
                {
                    Kappa = workflow.RiskKappa,
                    Rho = workflow.RiskRho,
                    PriorStrength = workflow.RiskPriorStrength,
                    BaseRatePrior = workflow.RiskBaseRatePrior,
                    DeadlineLaneDays = workflow.RiskDeadlineLaneDays,
                    KeyHistoryHalfLifeDays = workflow.RiskKeyHistoryHalfLifeDays,
                    ImpactWeights = workflow.RiskImpactWeights,
                    MoneyBands = workflow.RiskMoneyBands,
                    QaSampleRate = workflow.RiskQaSampleRate
                });

                op.Rows(settings.Count);

                return new CaseWorkflowRiskSummaryDto
                {
                    CaseWorkflowGuid = caseWorkflowGuid,
                    LearningGapId = (int)OutcomeCoverage.Gap(outcomes),
                    Settings =
                    [
                        .. settings.Select(s => new CaseWorkflowRiskSummarySettingDto
                        {
                            SettingId = (int)s.Kind, Value = s.Value, EnvironmentDefault = s.EnvironmentDefault
                        })
                    ]
                };
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }
    }
}