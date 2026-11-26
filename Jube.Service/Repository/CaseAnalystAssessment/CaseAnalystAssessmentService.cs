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
using Jube.Validations.Repository.CaseAnalystAssessment;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Service.Exceptions.Repository.CaseAnalystAssessment;
using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseAnalystAssessment;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using LinqToDB.Async;

namespace Jube.Service.Repository.CaseAnalystAssessment
{
    public sealed class CaseAnalystAssessmentService
    {
        public const int CasePermission = 1;
        public const int MaximumReason = CaseAnalystAssessmentDtoValidator.MaxReasonLength;
        private const int HistoryTake = 20;
        private static readonly int[] permissions = [CasePermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly CaseAnalystAssessmentDtoValidator validator;

        private CaseAnalystAssessmentService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            validator = new CaseAnalystAssessmentDtoValidator(strings);
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseAnalystAssessmentService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseAnalystAssessmentService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseAnalystAssessmentResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseAnalystAssessment.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseAnalystAssessmentResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseAnalystAssessment.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseAnalystAssessmentResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseAnalystAssessmentService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Shows the analyst's own view of how likely a case is to be confirmed: the view that " +
                     "stands now and every view recorded before it, withdrawn ones included, with the computed " +
                     "likelihood in force at the time of each. Use it before recording a new view.")]
        [ServiceOperation("CaseAnalystAssessmentList", OperationKind.Read, Idempotent = true)]
        public async Task<CaseAnalystAssessmentStateDto> ListAsync(
            [Description("Numeric identifier of the case.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAnalystAssessment", "List", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("CaseAnalystAssessment.List");
                await EnsureVisibleAsync("CaseAnalystAssessment.List", caseId, token).ConfigureAwait(false);

                var rows = await new CaseAnalystAssessmentRepository(dbContext, tenantRegistryId, userName)
                    .GetByCaseIdOrderByIdDescAsync(caseId, HistoryTake, token).ConfigureAwait(false);

                var history = rows.Select(s => CaseAnalystAssessmentMapper.ToDto(s, userName)).ToList();
                op.Entity(caseId);
                op.Rows(history.Count);

                return new CaseAnalystAssessmentStateDto
                {
                    Current = history.FirstOrDefault(f => f.WithdrawnDate is null),
                    History = history
                };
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
                log.Error($"CaseAnalystAssessment.List: unexpected failure caseId={caseId} user={userName}", ex);
                throw;
            }
        }

        [Description("Records the caller's own view of a case's likelihood (low, medium or high) with a " +
                     "mandatory reason, beside the computed likelihood. It never replaces the computed value " +
                     "or changes the ranking, and a newer view supersedes an earlier one, which stays in the " +
                     "history.")]
        [ServiceOperation("CaseAnalystAssessmentRecord", OperationKind.Write)]
        public async Task<CaseAnalystAssessmentDto> RecordAsync(
            [Description("The assessment: the numeric case id, the likelihood (1 Low, 2 Medium, 3 High) and the reason, at most 1000 characters.")]
            CaseAnalystAssessmentDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAnalystAssessment", "Record", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseAnalystAssessment.Record");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseAnalystAssessment.Record: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                await EnsureVisibleAsync("CaseAnalystAssessment.Record", model.CaseId, token).ConfigureAwait(false);

                var computed = await new CaseRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(model.CaseId, token).ConfigureAwait(false);

                var repository = new CaseAnalystAssessmentRepository(dbContext, tenantRegistryId, userName);
                var standing = await repository.GetStandingLikelihoodByCaseIdAsync(model.CaseId, token)
                    .ConfigureAwait(false);

                var row = new Data.Poco.CaseAnalystAssessment
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = tenantRegistryId,
                    CaseId = model.CaseId,
                    LikelihoodId = (short)model.LikelihoodId,
                    Reason = model.Reason!.Trim(),
                    ComputedSequence = computed?.RiskSequence,
                    ComputedLikelihoodProbability = computed?.RiskLikelihoodProbability,
                    CreatedUser = userName,
                    CreatedDate = DateTime.UtcNow
                };

                await repository.InsertAsync(row, token).ConfigureAwait(false);

                await new CaseEventRepository(dbContext, userName).InsertAsync(new Data.Poco.CaseEvent
                {
                    CaseId = model.CaseId,
                    CaseKey = computed?.CaseKey,
                    CaseKeyValue = computed?.CaseKeyValue,
                    CaseEventTypeId = CaseEventRepository.AnalystAssessmentRecordedEventTypeId,
                    Before = standing?.ToString(CultureInfo.InvariantCulture),
                    After = row.LikelihoodId.ToString(CultureInfo.InvariantCulture)
                }, token).ConfigureAwait(false);

                op.Entity(model.CaseId);
                op.Created();

                return CaseAnalystAssessmentMapper.ToDto(row, userName);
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
                log.Error($"CaseAnalystAssessment.Record: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Withdraws an assessment the caller recorded, so that it no longer stands; it stays in " +
                     "the history marked withdrawn. Only the author may withdraw it, and a withdrawn " +
                     "assessment cannot be withdrawn again.")]
        [ServiceOperation("CaseAnalystAssessmentWithdraw", OperationKind.Write)]
        public async Task WithdrawAsync(
            [Description("The withdrawal: the guid of the assessment, from CaseAnalystAssessmentList.")]
            CaseAnalystAssessmentWithdrawDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAnalystAssessment", "Withdraw", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseAnalystAssessment.Withdraw");

                var target = await new CaseAnalystAssessmentRepository(dbContext, tenantRegistryId, userName)
                    .GetByGuidAsync(model.Guid, token).ConfigureAwait(false);

                if (target is null)
                {
                    throw new NotFoundException(strings[CaseAnalystAssessmentResources.AssessmentNotFound]);
                }

                await EnsureVisibleAsync("CaseAnalystAssessment.Withdraw", target.CaseId, token).ConfigureAwait(false);

                if (!string.Equals(target.CreatedUser, userName, StringComparison.Ordinal))
                {
                    throw new ConflictException(strings[CaseAnalystAssessmentResources.WithdrawByAnotherUser]);
                }

                var withdrawn = target.WithdrawnDate is null
                    ? await new CaseAnalystAssessmentRepository(dbContext, tenantRegistryId, userName)
                        .WithdrawAsync(model.Guid, DateTime.UtcNow, token)
                        .ConfigureAwait(false)
                    : 0;

                if (withdrawn > 0)
                {
                    var key = await new CaseRepository(dbContext, tenantRegistryId)
                        .GetByIdAsync(target.CaseId, token).ConfigureAwait(false);

                    await new CaseEventRepository(dbContext, userName).InsertAsync(new Data.Poco.CaseEvent
                    {
                        CaseId = target.CaseId,
                        CaseKey = key?.CaseKey,
                        CaseKeyValue = key?.CaseKeyValue,
                        CaseEventTypeId = CaseEventRepository.AnalystAssessmentWithdrawnEventTypeId,
                        Before = target.LikelihoodId.ToString(CultureInfo.InvariantCulture)
                    }, token).ConfigureAwait(false);
                }

                op.Entity(target.CaseId);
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
                log.Error($"CaseAnalystAssessment.Withdraw: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[CaseAnalystAssessmentResources.PermissionDenied], permissions);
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

            throw new NotFoundException(strings[CaseAnalystAssessmentResources.CaseNotFound]);
        }
    }
}
