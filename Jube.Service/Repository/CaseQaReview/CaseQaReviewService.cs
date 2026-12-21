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
using Jube.Resources;
using Jube.Validations.Repository.CaseQaReview;
using Microsoft.Extensions.Localization;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseQaReview;
using Jube.Service.Exceptions.Repository.CaseQaReview;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Repository.CaseQaReview
{
    public sealed class CaseQaReviewService
    {
        public const int CasePermission = 1;
        public const int MaximumComment = CaseQaReviewDtoValidator.MaxCommentLength;
        private const byte ClosedStatus = 3;
        private const byte QaPicked = 2;
        private static readonly int[] permissions = [CasePermission];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly CaseQaReviewDtoValidator validator;

        private CaseQaReviewService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            validator = new CaseQaReviewDtoValidator(strings);
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseQaReviewService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseQaReviewService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseQaReviewResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseQaReview.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseQaReviewResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseQaReview.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseQaReviewResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseQaReviewService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Says whether the caller may quality-review a closed case (it was picked for sampling, is " +
                     "closed, and was not closed by the caller) and lists the reviews already made of it.")]
        [ServiceOperation("CaseQaReviewList", OperationKind.Read, Idempotent = true)]
        public async Task<CaseQaReviewStateDto> ListAsync(
            [Description("Numeric identifier of the case.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseQaReview", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseQaReview.List");
                await EnsureVisibleAsync("CaseQaReview.List", caseId, token).ConfigureAwait(false);

                var reviews = await new CaseQaReviewRepository(dbContext)
                    .GetByCaseIdOrderByIdDescAsync(caseId, 20, token)
                    .ConfigureAwait(false);

                var target = await new CaseRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(caseId, token).ConfigureAwait(false);

                var hasRecommendation = (await new CaseAgentRunRepository(dbContext)
                        .GetByCaseIdOrderByIdDescAsync(caseId, 10, token).ConfigureAwait(false))
                    .Any(a => a.StateId != (short)CaseAgentRunState.Superseded);

                op.Entity(caseId);
                op.Rows(reviews.Count);

                return new CaseQaReviewStateDto
                {
                    Eligible = target is { QaSampleStatusId: QaPicked, ClosedStatusId: ClosedStatus }
                               && !string.Equals(target.ClosedUser, userName, StringComparison.OrdinalIgnoreCase),
                    HasRecommendation = hasRecommendation,
                    Reviews = CaseQaReviewMapper.ToDto(reviews.Where(w => w.TenantRegistryId == tenantRegistryId))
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
                log.Error($"CaseQaReview.List: unexpected failure caseId={caseId} user={userName}", ex);
                throw;
            }
        }

        [Description("Records the caller's quality review of a closed case that was picked for sampling: a " +
                     "pass or fail verdict on how the analyst handled it, a verdict on the triage agent's " +
                     "recommendation where there was one, and an optional comment. Refused when the case is " +
                     "not eligible for review by the caller.")]
        [ServiceOperation("CaseQaReviewSubmit", OperationKind.Write)]
        public async Task SubmitAsync(
            [Description(
                "The review: the numeric case id, the analyst verdict (1 Pass, 2 Fail, 3 Not applicable), the agent verdict (same values, empty when there was no recommendation) and an optional comment of at most 1000 characters.")]
            CaseQaReviewDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseQaReview", "Submit", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseQaReview.Submit");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseQaReview.Submit: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                await EnsureVisibleAsync("CaseQaReview.Submit", model.CaseId, token).ConfigureAwait(false);

                var target = await new CaseRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(model.CaseId, token).ConfigureAwait(false);

                if (target is null)
                {
                    throw new NotFoundException(strings[CaseQaReviewResources.CaseNotFound]);
                }

                if (target.QaSampleStatusId != QaPicked)
                {
                    throw Invalid("CaseQaReview.Submit", nameof(CaseQaReviewDto.CaseId),
                        CaseQaReviewResources.CaseNotPickedForQualityReview, "CaseNotPickedForQualityReview");
                }

                if (target.ClosedStatusId != ClosedStatus)
                {
                    throw Invalid("CaseQaReview.Submit", nameof(CaseQaReviewDto.CaseId),
                        CaseQaReviewResources.CaseNotClosed, "CaseNotClosed");
                }

                if (string.Equals(target.ClosedUser, userName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(strings[CaseQaReviewResources.ReviewerClosedCase]);
                }

                Guid? run = null;

                if (model.AgentVerdictId is not null)
                {
                    var latest = (await new CaseAgentRunRepository(dbContext)
                        .GetByCaseIdOrderByIdDescAsync(model.CaseId, 10, token)
                        .ConfigureAwait(false)).FirstOrDefault(r => r.StateId != (short)CaseAgentRunState.Superseded);

                    if (latest is null)
                    {
                        throw Invalid("CaseQaReview.Submit", nameof(CaseQaReviewDto.AgentVerdictId),
                            CaseQaReviewResources.AgentVerdictIdNoRecommendation, "AgentVerdictIdNoRecommendation");
                    }

                    run = latest.Guid;
                }

                await new CaseQaReviewRepository(dbContext).InsertAsync(new Data.Poco.CaseQaReview
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = tenantRegistryId,
                    CaseId = model.CaseId,
                    ReviewerUser = userName,
                    AnalystVerdictId = (short)model.AnalystVerdictId,
                    AgentVerdictId = (short?)model.AgentVerdictId,
                    CaseAgentRunGuid = run,
                    Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim(),
                    CreatedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);

                op.Entity(model.CaseId);
                op.Subject(model.CaseId);
                op.Created();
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
                log.Error($"CaseQaReview.Submit: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[CaseQaReviewResources.PermissionDenied], permissions);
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

            throw new NotFoundException(strings[CaseQaReviewResources.CaseNotFound]);
        }
    }
}