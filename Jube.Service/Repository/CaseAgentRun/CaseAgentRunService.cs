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
using Jube.Validations.Repository.CaseAgentRun;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Service.Exceptions.Repository.CaseAgentRun;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseAgentRun;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Service.Repository.CaseAgentRun
{
    public sealed class CaseAgentRunService
    {
        public const int CasePermission = 1;
        public const int MaximumReason = CaseAgentRunDecisionDtoValidator.MaxReasonLength;
        private static readonly int[] permissions = [CasePermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly CaseAgentRunDecisionDtoValidator validator;

        private CaseAgentRunService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            validator = new CaseAgentRunDecisionDtoValidator(strings);
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseAgentRunService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseAgentRunService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseAgentRunResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseAgentRun.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseAgentRunResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseAgentRun.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseAgentRunResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseAgentRunService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the recommendations the case triage agent has made about an open case, each with " +
                     "its recommended outcome, its rationale and evidence, and whether an analyst accepted or " +
                     "overrode it. The agent only recommends; nothing listed here closes a case, and accepting " +
                     "or overriding is a human decision made on the case page.")]
        [ServiceOperation("CaseAgentRunListByCaseId", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseAgentRunDto>> ListAsync(
            [Description("Numeric identifier of the case.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentRun", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseAgentRun.List");
                await EnsureVisibleAsync("CaseAgentRun.List", caseId, token).ConfigureAwait(false);

                var runs = await new CaseAgentRunRepository(dbContext).GetByCaseIdOrderByIdDescAsync(caseId, 10, token)
                    .ConfigureAwait(false);

                var dtos = CaseAgentRunMapper.ToDto(runs.Where(w => w.TenantRegistryId == tenantRegistryId));
                op.Entity(caseId);
                op.Rows(dtos.Count);

                return dtos;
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
                log.Error($"CaseAgentRun.List: unexpected failure caseId={caseId} user={userName}", ex);
                throw;
            }
        }

        public async Task DecideAsync(CaseAgentRunDecisionDto? model, CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentRun", "Decide", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseAgentRun.Decide");

                var reason = string.IsNullOrWhiteSpace(model.Reason) ? null : model.Reason.Trim();

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseAgentRun.Decide: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var repository = new CaseAgentRunRepository(dbContext);
                var run = await repository.GetByGuidAsync(model.Guid, token).ConfigureAwait(false);

                if (run is null || run.TenantRegistryId != tenantRegistryId)
                {
                    throw new NotFoundException(strings[CaseAgentRunResources.RecommendationNotFound]);
                }

                await EnsureVisibleAsync("CaseAgentRun.Decide", run.CaseId, token).ConfigureAwait(false);

                var state = model.Accept ? CaseAgentRunState.Accepted : CaseAgentRunState.Overridden;

                if (await repository.DecideAsync(run.Guid, (short)state, model.Accept ? null : reason, userName, token)
                        .ConfigureAwait(false) == 0)
                {
                    throw new ConflictException(strings[CaseAgentRunResources.RecommendationAlreadyDecided]);
                }

                var theCase = await new CaseRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(run.CaseId, token).ConfigureAwait(false);

                await new CaseEventRepository(dbContext, userName).InsertAsync(new Data.Poco.CaseEvent
                {
                    CaseId = run.CaseId,
                    CaseKey = theCase?.CaseKey,
                    CaseKeyValue = theCase?.CaseKeyValue,
                    CaseEventTypeId = model.Accept
                        ? CaseEventRepository.TriageAcceptedEventTypeId
                        : CaseEventRepository.TriageOverriddenEventTypeId,
                    Before = run.RecommendedOutcomeId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    After = model.Accept ? null : reason
                }, token).ConfigureAwait(false);

                if (!model.Accept)
                {
                    await Jube.Service.Query.CaseTriage.QaDisagreementSampling
                        .ApplyAsync(dbContext, userName, run.CaseId, token).ConfigureAwait(false);
                }

                op.Entity(run.CaseId);
                op.Updated();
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
            catch (ConflictException)
            {
                op.Outcome("conflict");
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
                log.Error($"CaseAgentRun.Decide: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[CaseAgentRunResources.PermissionDenied], permissions);
        }

        private DtoValidationException Invalid(string op, string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }

        private async Task EnsureVisibleAsync(string op, int caseId, CancellationToken token)
        {
            var visible = await new CaseRepository(dbContext, userName)
                .GetVisibleIdsActiveOnlyAsync([caseId], token).ConfigureAwait(false);

            if (visible.Count != 0)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: caseId={caseId} not found or not visible user={userName}");
            }

            throw new NotFoundException(strings[CaseAgentRunResources.CaseNotFound]);
        }
    }
}
