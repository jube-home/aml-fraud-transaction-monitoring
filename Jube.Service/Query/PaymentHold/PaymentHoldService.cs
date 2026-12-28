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
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Query;
using Jube.Data.Query.GetModelApprovalRequirementsQuery;
using Jube.Data.Query.GetModelHoldTransactionsQuery;
using Jube.Data.Query.Models;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Dto.Query.PaymentHold;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Exceptions.Query.CaseHold;
using Jube.Service.Exceptions.Query.PaymentHold;
using Jube.Service.Observability;
using Jube.Service.Query.PaymentHold.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Query.PaymentHold;
using log4net;
using Microsoft.Extensions.Localization;
using Npgsql;
using DtoValidationException = Jube.Service.Exceptions.Query.PaymentHold.DtoValidationException;
using ForbiddenException = Jube.Service.Exceptions.Query.PaymentHold.ForbiddenException;
using NotAuthenticatedException = Jube.Service.Exceptions.Query.PaymentHold.NotAuthenticatedException;
using NotFoundException = Jube.Service.Exceptions.Query.PaymentHold.NotFoundException;

namespace Jube.Service.Query.PaymentHold
{
    public sealed class PaymentHoldService
    {
        private const string Area = "PaymentHold";
        public const int RequestPermission = 92;
        private static readonly int[] requestPermissions = [RequestPermission];

        private static readonly int[] approvePermissions = [EntityApprovalService.AllowApprovalPermission];

        private static readonly int[] applyPermissions =
            [RequestPermission, EntityApprovalService.AllowApprovalPermission];

        private static readonly int[] readPermissions =
        [
            RequestPermission, EntityApprovalService.AllowApprovalPermission,
            EntityApprovalService.ViewPendingApprovalsPermission
        ];

        private readonly EntityApprovalService approvalService;
        private readonly ApprovalRequirements approvalRequirements;
        private readonly ILog auditLog;
        private readonly PaymentHoldCore core;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly EntityAnalysisModelHoldDecisionRepository requestRepository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly PaymentHoldRequestCreateDtoValidator validator;

        private PaymentHoldService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, ApprovalRequirements approvalRequirements, PaymentHoldCore core)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.approvalRequirements = approvalRequirements;
            this.core = core;
            approvalService = new EntityApprovalService(dbContext, userName, tenantRegistryId, permissionValidation,
                log, approvalRequirements, serviceChangeBus);
            requestRepository = new EntityAnalysisModelHoldDecisionRepository(dbContext, tenantRegistryId, userName);
            validator = new PaymentHoldRequestCreateDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static IReadOnlyList<int> RequiredRequestPermissions => requestPermissions;

        public static IReadOnlyList<int> RequiredApprovePermissions => approvePermissions;

        public static IReadOnlyList<int> RequiredApplyPermissions => applyPermissions;

        public static Task<PaymentHoldService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                dynamicEnvironment, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<PaymentHoldService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(PaymentHoldResources));

            var tenantRegistryId = string.IsNullOrWhiteSpace(userName)
                ? null
                : await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                    .ConfigureAwait(false);

            if (tenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{Area}.Create: user '{userName}' is not signed in to a tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[PaymentHoldResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName!, log, token)
                .ConfigureAwait(false);

            return new PaymentHoldService(dbContext, userName!, tenantRegistryId.Value, permissionValidation, log,
                auditLog, serviceChangeBus, strings,
                ApprovalRequirements.FromSettings(dynamicEnvironment.AppSettings),
                new PaymentHoldCore(dbContext, userName!, tenantRegistryId.Value, log, stringLocalizerFactory,
                    dynamicEnvironment));
        }

        [Description("Lists the payments held, declined, released or refused on the transactions of a model, oldest " +
                     "transaction first and no more than the limit, with the approved release hook that would release " +
                     "each and any open request to release or refuse it outside a case. Nothing is changed.")]
        [ServiceOperation("PaymentHoldList", OperationKind.Read, Idempotent = true)]
        public async Task<PaymentHoldPageDto> ListAsync(
            [Description("Server-assigned identifier of the model.")]
            int entityAnalysisModelId,
            [Description(
                "Only holds in this state: 1 Held, 2 Declined, 3 Released, 4 Refused. All states when omitted.")]
            int? stateId = null,
            [Description("Only transactions that took place at or after this time.")]
            DateTime? from = null,
            [Description("Only transactions that took place at or before this time.")]
            DateTime? to = null,
            [Description("The NextCursor of the page before, to read later holds.")]
            long? cursor = null,
            [Description("Only the transaction key value that matches this exactly.")]
            string? entryKeyValue = null,
            [Description("1 only holds past their due date, 2 only holds that are not.")]
            int? dueId = null,
            [Description(
                "1 only holds with an open request, 2 only those awaiting the caller's approval, 3 only those with no request.")]
            int? requestFilterId = null,
            [Description("Only holds of this response elevation range.")]
            int? rangeId = null,
            [Description("The most holds to return: 50, 100 or 250. 100 when omitted.")]
            int? limit = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.List", readPermissions);

                var filter = new PaymentHoldFilterDto
                {
                    StateId = stateId, DueId = dueId, RequestFilterId = requestFilterId, RangeId = rangeId,
                    Limit = limit, EntryKeyValue = entryKeyValue
                };
                var results = await new PaymentHoldFilterDtoValidator(strings).ValidateAsync(filter, token)
                    .ConfigureAwait(false);

                if (!results.IsValid)
                {
                    throw new DtoValidationException(results);
                }

                await EnsureModelVisibleAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                var size = limit ?? GetModelHoldTransactionsQuery.DefaultLimit;
                var awaiting = requestFilterId == (int)HoldRequestFilter.AwaitingMyApproval;
                var required = await RequiredAsync(entityAnalysisModelId, token).ConfigureAwait(false);
                var rows = awaiting && !permissionValidation.Validate(approvePermissions)
                    ? []
                    : await new GetModelHoldTransactionsQuery(dbContext).ExecuteAsync(entityAnalysisModelId,
                        tenantRegistryId, stateId, from?.ToUniversalTime(), to?.ToUniversalTime(), cursor,
                        overdue: dueId == null ? null : dueId == (int)HoldDueFilter.Overdue,
                        entryKeyValue: string.IsNullOrWhiteSpace(entryKeyValue) ? null : entryKeyValue.Trim(),
                        rangeId: rangeId,
                        requested: requestFilterId switch
                        {
                            (int)HoldRequestFilter.Requested => true,
                            (int)HoldRequestFilter.NotRequested => false,
                            _ => null
                        },
                        awaitingApprovalBy: awaiting ? userName : null,
                        mayApproveOwn: permissionValidation.Landlord, approvalsRequired: required,
                        limit: size, token: token).ConfigureAwait(false);

                var hooks = await core.HooksAsync(entityAnalysisModelId, token).ConfigureAwait(false);
                var requests = await requestRepository.GetByEntryGuidsAsync(entityAnalysisModelId,
                    [.. rows.Select(s => s.EntityAnalysisModelInstanceEntryGuid)], token).ConfigureAwait(false);
                var approvals = await ApprovalRowsAsync([.. requests.Select(s => s.Id)], token).ConfigureAwait(false);

                var holds = new List<PaymentHoldDto>();

                // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
                foreach (var row in rows)
                {
                    var hold = ResponseHoldJson.Read(row.Json);

                    if (hold == null)
                    {
                        continue;
                    }

                    var hook = hold.StateId == (int)ResponseHoldState.Held
                        ? PaymentHoldHooks.Select(hooks, PaymentHoldHooks.PayloadOf(row.Json))
                        : null;
                    var request = requests.FirstOrDefault(f =>
                        f.EntityAnalysisModelInstanceEntryGuid == row.EntityAnalysisModelInstanceEntryGuid);

                    holds.Add(new PaymentHoldDto
                    {
                        Id = row.Id,
                        EntityAnalysisModelInstanceEntryGuid = row.EntityAnalysisModelInstanceEntryGuid,
                        EntryKeyValue = row.EntryKeyValue,
                        ReferenceDate = ToOffset(row.ReferenceDate),
                        StateId = hold.StateId,
                        RangeName = hold.RangeName,
                        Elevation = hold.Elevation,
                        StampedDate = new DateTimeOffset(DateTime.SpecifyKind(hold.StampedDate, DateTimeKind.Utc)),
                        DueDate = ToOffset(hold.DueDate?.ToUniversalTime()),
                        Decision = hold.Decision,
                        Legs = hold.Legs,
                        ReleaseHookName = hook?.Name,
                        RefuseCallsHook = !string.IsNullOrWhiteSpace(hook?.RefuseUrl),
                        Request = request == null
                            ? null
                            : RequestDto(request, hold, [.. approvals.Where(w => w.EntityId == request.Id)],
                                required)
                    });
                }

                op.Rows(holds.Count);

                return new PaymentHoldPageDto
                {
                    Rows = holds,
                    NextCursor = rows.Count == size ? rows[^1].Id : null,
                    CanRequest = permissionValidation.Validate(requestPermissions),
                    Ranges =
                    [
                        .. (await new EntityAnalysisModelResponseElevationRangeRepository(dbContext, tenantRegistryId)
                            .GetNamedByEntityAnalysisModelIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                        .Select(range => new PaymentHoldRangeDto { Id = range.Id, Name = range.Name })
                    ]
                };
            }
            catch (Exception ex)
            {
                Observe(op, "List", ex);
                throw;
            }
        }

        [Description(
            "Asks for a held payment to be released or refused outside a case. Nothing is called and nothing " +
            "moves: another user approves the request first. One request can be open for a payment, only " +
            "a Held payment can be requested, and a release needs a release hook that handles it.")]
        [ServiceOperation("PaymentHoldRequest", OperationKind.Write, Idempotent = false)]
        public async Task<PaymentHoldResultDto> RequestAsync(
            [Description("The model, the held transaction, the action and the reason.")]
            PaymentHoldRequestCreateDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Request", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Request", requestPermissions);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    throw new DtoValidationException(results);
                }

                await EnsureModelVisibleAsync(model.EntityAnalysisModelId, token).ConfigureAwait(false);

                var (row, hold) = await LoadHoldAsync(model.EntityAnalysisModelId,
                    model.EntityAnalysisModelInstanceEntryGuid, token).ConfigureAwait(false);

                if (hold == null || row == null)
                {
                    throw NotFound($"{Area}.Request");
                }

                if (hold.StateId != (int)ResponseHoldState.Held)
                {
                    throw new HoldStateException(strings[PaymentHoldResources.NotHeld]);
                }

                var open = await requestRepository.GetByEntryGuidsAsync(model.EntityAnalysisModelId,
                    [model.EntityAnalysisModelInstanceEntryGuid], token).ConfigureAwait(false);

                if (open.Count > 0)
                {
                    throw new RequestConflictException(strings[PaymentHoldResources.RequestExists]);
                }

                if (model.ActionId == (int)HoldDecisionAction.Release)
                {
                    var hooks = await core.HooksAsync(model.EntityAnalysisModelId, token).ConfigureAwait(false);
                    var hook = PaymentHoldHooks.Select(hooks, PaymentHoldHooks.PayloadOf(row.Json));

                    if (string.IsNullOrWhiteSpace(hook?.ReleaseUrl))
                    {
                        throw new NoReleaseHookException(strings[PaymentHoldResources.NoReleaseHook]);
                    }
                }

                EntityAnalysisModelHoldDecision saved;

                try
                {
                    saved = await requestRepository.InsertAsync(new EntityAnalysisModelHoldDecision
                    {
                        EntityAnalysisModelId = model.EntityAnalysisModelId,
                        EntityAnalysisModelInstanceEntryGuid = model.EntityAnalysisModelInstanceEntryGuid,
                        EntryKeyValue = row.EntryKeyValue,
                        ActionId = (byte)model.ActionId,
                        Reason = model.Reason!.Trim(),
                        RangeName = hold.RangeName,
                        Elevation = hold.Elevation
                    }, token).ConfigureAwait(false);
                }
                catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
                {
                    throw new RequestConflictException(strings[PaymentHoldResources.RequestExists]);
                }

                op.Entity(saved.Id);
                op.Version(1);
                op.Created();

                return await ApplyWhenNoApprovalIsRequiredAsync(saved, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Observe(op, "Request", ex);
                throw;
            }
        }

        [Description("Approves a request to release or refuse a held payment. The maker cannot approve their own " +
                     "request unless a landlord. When enough distinct users have approved, the release hook is " +
                     "called at once. SIDE EFFECTS: may make an outbound call that moves money and send the " +
                     "email or SMS the release hook enables; not idempotent.")]
        [ServiceOperation("PaymentHoldApprove", OperationKind.Write, Idempotent = false)]
        public async Task<PaymentHoldResultDto> ApproveAsync(
            [Description("The request, its version and an optional note.")]
            PaymentHoldRequestActionDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Approve", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Approve", approvePermissions);

                var request = await LoadRequestAsync(model.Id, "Approve", token).ConfigureAwait(false);

                await approvalService.ApproveHoldDecisionAsync(request.Id, model.Version, model.Note, token)
                    .ConfigureAwait(false);

                var approvals = await ApprovalRowsAsync([request.Id], token).ConfigureAwait(false);

                op.Entity(request.Id);
                op.Updated();

                return IsApproved(request, approvals)
                    ? await ApplyApprovedAsync(request, approvals, false, token).ConfigureAwait(false)
                    : Result(request, HoldDecisionRequestStatus.AwaitingApproval);
            }
            catch (Exception ex)
            {
                Observe(op, "Approve", ex);
                throw;
            }
        }

        [Description("Rejects a request to release or refuse a held payment. Nothing is called.")]
        [ServiceOperation("PaymentHoldReject", OperationKind.Write, Idempotent = false)]
        public async Task<PaymentHoldResultDto> RejectAsync(
            [Description("The request, its version and an optional note.")]
            PaymentHoldRequestActionDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Reject", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Reject", approvePermissions);

                var request = await LoadRequestAsync(model.Id, "Reject", token).ConfigureAwait(false);

                await approvalService.RejectHoldDecisionAsync(request.Id, model.Version, model.Note, token)
                    .ConfigureAwait(false);

                op.Entity(request.Id);
                op.Updated();

                return Result(request, HoldDecisionRequestStatus.Rejected);
            }
            catch (Exception ex)
            {
                Observe(op, "Reject", ex);
                throw;
            }
        }

        [Description("Applies again a request that is approved but was not applied because the release hook did not " +
                     "answer 200. No new approval is needed. SIDE EFFECTS: an outbound call that moves money; not " +
                     "idempotent.")]
        [ServiceOperation("PaymentHoldApply", OperationKind.Write, Idempotent = false)]
        public async Task<PaymentHoldResultDto> ApplyAsync(
            [Description("The approved request and its version.")]
            PaymentHoldRequestActionDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Apply", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Apply", applyPermissions);

                var request = await LoadRequestAsync(model.Id, "Apply", token).ConfigureAwait(false);
                var approvals = await ApprovalRowsAsync([request.Id], token).ConfigureAwait(false);

                if (model.Version != request.Version || !IsApproved(request, approvals))
                {
                    throw new RequestConflictException(strings[PaymentHoldResources.NotApproved]);
                }

                op.Entity(request.Id);

                return await ApplyApprovedAsync(request, approvals, true, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Observe(op, "Apply", ex);
                throw;
            }
        }

        [Description("Retracts a request that has not been applied, so that a new one can be made. Only its maker " +
                     "or a landlord may. Nothing is called.")]
        [ServiceOperation("PaymentHoldRetract", OperationKind.Write, Idempotent = false)]
        public async Task<PaymentHoldResultDto> RetractAsync(
            [Description("The request.")] PaymentHoldRequestActionDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Retract", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Retract", requestPermissions);

                var request = await LoadRequestAsync(model.Id, "Retract", token).ConfigureAwait(false);
                EnsureMaker(request);

                var (_, hold) = await LoadHoldAsync(request.EntityAnalysisModelId.GetValueOrDefault(),
                    request.EntityAnalysisModelInstanceEntryGuid, token).ConfigureAwait(false);

                if (HoldDecisionStatusResolver.Resolve(request.Id, hold, false, false) ==
                    HoldDecisionRequestStatus.Applied)
                {
                    throw new RequestConflictException(strings[PaymentHoldResources.NotRetractable]);
                }

                await requestRepository.DeleteAsync(request.Id, token).ConfigureAwait(false);

                op.Entity(request.Id);
                op.Deleted();

                return Result(request, HoldDecisionRequestStatus.Overtaken);
            }
            catch (Exception ex)
            {
                Observe(op, "Retract", ex);
                throw;
            }
        }

        [Description("Resubmits a rejected request unchanged, opening a new approval. Only its maker or a landlord " +
                     "may. Nothing is called.")]
        [ServiceOperation("PaymentHoldResubmit", OperationKind.Write, Idempotent = false)]
        public async Task<PaymentHoldResultDto> ResubmitAsync(
            [Description("The rejected request and an optional note.")]
            PaymentHoldRequestActionDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Resubmit", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Resubmit", requestPermissions);

                var request = await LoadRequestAsync(model.Id, "Resubmit", token).ConfigureAwait(false);
                EnsureMaker(request);

                EntityAnalysisModelHoldDecision saved;

                try
                {
                    saved = await requestRepository.ResubmitAsync(request.Id, model.Note, token).ConfigureAwait(false);
                }
                catch (InvalidOperationException)
                {
                    throw new RequestConflictException(strings[PaymentHoldResources.NotRejected]);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                return await ApplyWhenNoApprovalIsRequiredAsync(saved, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Observe(op, "Resubmit", ex);
                throw;
            }
        }

        private async Task<int> RequiredAsync(int entityAnalysisModelId, CancellationToken token)
        {
            var requirements = await new GetModelApprovalRequirementsQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(entityAnalysisModelId, approvalRequirements, token).ConfigureAwait(false);

            return requirements.For(EntityApprovalKind.EntityAnalysisModelHoldDecision);
        }

        private async Task<PaymentHoldResultDto> ApplyWhenNoApprovalIsRequiredAsync(
            EntityAnalysisModelHoldDecision request, CancellationToken token)
        {
            var settled = await approvalService.ApproveWhenNoneRequiredAsync(
                EntityApprovalKind.EntityAnalysisModelHoldDecision, request.Id, token).ConfigureAwait(false);

            if (!settled)
            {
                return Result(request, HoldDecisionRequestStatus.AwaitingApproval);
            }

            var approvals = await ApprovalRowsAsync([request.Id], token).ConfigureAwait(false);

            return await ApplyApprovedAsync(request, approvals, false, token).ConfigureAwait(false);
        }

        private async Task<PaymentHoldResultDto> ApplyApprovedAsync(EntityAnalysisModelHoldDecision request,
            List<EntityApprovalRow> approvals, bool refuseWhenOvertaken, CancellationToken token)
        {
            var modelId = request.EntityAnalysisModelId.GetValueOrDefault();
            var (row, hold) = await LoadHoldAsync(modelId, request.EntityAnalysisModelInstanceEntryGuid, token)
                .ConfigureAwait(false);
            var status = HoldDecisionStatusResolver.Resolve(request.Id, hold, false, true);

            // codeql[cs/constant-condition]
            if (status != HoldDecisionRequestStatus.ApprovedNotApplied || row == null || hold == null)
            {
                return refuseWhenOvertaken
                    ? throw new HoldStateException(strings[PaymentHoldResources.NotHeld])
                    : Result(request, status);
            }

            var release = request.ActionId == (byte)HoldDecisionAction.Release;
            var payload = PaymentHoldHooks.PayloadOf(row.Json);
            var hooks = await core.HooksAsync(modelId, token).ConfigureAwait(false);
            var hook = PaymentHoldHooks.Select(hooks, payload);

            if (release && string.IsNullOrWhiteSpace(hook?.ReleaseUrl))
            {
                throw new NoReleaseHookException(strings[PaymentHoldResources.NoReleaseHook]);
            }

            PaymentHoldOutcome outcome;

            try
            {
                outcome = await core.DecideAsync(new PaymentHoldCommand(release, modelId,
                    request.EntityAnalysisModelInstanceEntryGuid, hook, payload, hold.RangeName, hold.Elevation,
                    request.Reason, request.CreatedUser, HoldDecisionOrigin.Model, null, request.Id,
                    ApproversOf(request, approvals)), token).ConfigureAwait(false);
            }
            catch (HoldStateException) when (!refuseWhenOvertaken)
            {
                var (_, current) = await LoadHoldAsync(modelId, request.EntityAnalysisModelInstanceEntryGuid, token)
                    .ConfigureAwait(false);

                return Result(request, HoldDecisionStatusResolver.Resolve(request.Id, current, false, true));
            }

            if (outcome.Failure != null)
            {
                throw new HoldHookException(outcome.Failure.Message, outcome.HttpStatus);
            }

            if (outcome.Update.Archive == null)
            {
                throw NotFound($"{Area}.Apply");
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"{Area}.Apply: request={request.Id} entry={request.EntityAnalysisModelInstanceEntryGuid} " +
                         $"hook={hook?.Name} status={outcome.HttpStatus} maker={request.CreatedUser} user={userName}");
            }

            var result = Result(request, HoldDecisionRequestStatus.Applied);
            result.ReleaseHookName = hook?.Name;
            result.HttpStatus = outcome.HttpStatus;

            return result;
        }

        private async Task<(GetModelHoldTransactionsQueryDto? Row, ResponseHold? Hold)> LoadHoldAsync(int modelId,
            Guid entryGuid, CancellationToken token)
        {
            var rows = await new GetModelHoldTransactionsQuery(dbContext).ExecuteAsync(modelId, tenantRegistryId,
                null, null, null, null, entryGuid, token: token).ConfigureAwait(false);
            var row = rows.FirstOrDefault();

            return (row, row == null ? null : ResponseHoldJson.Read(row.Json));
        }

        private async Task<EntityAnalysisModelHoldDecision> LoadRequestAsync(int id, string operation,
            CancellationToken token)
        {
            var request = await requestRepository.GetByIdAsync(id, token).ConfigureAwait(false) ??
                          throw NotFound($"{Area}.{operation}");

            await EnsureModelVisibleAsync(request.EntityAnalysisModelId.GetValueOrDefault(), token)
                .ConfigureAwait(false);

            return request;
        }

        private async Task EnsureModelVisibleAsync(int entityAnalysisModelId, CancellationToken token)
        {
            if (!await new EntityAnalysisModelReleaseHookRepository(dbContext, tenantRegistryId)
                    .ParentModelVisibleAsync(entityAnalysisModelId, token).ConfigureAwait(false))
            {
                throw NotFound($"{Area}.Model");
            }
        }

        private async Task<List<EntityApprovalRow>> ApprovalRowsAsync(List<int> ids, CancellationToken token)
        {
            if (ids.Count == 0)
            {
                return [];
            }

            return await new EntityApprovalRepository(dbContext, tenantRegistryId)
                .GetRowsByKindAndEntityIdsAsync(EntityApprovalKind.EntityAnalysisModelHoldDecision, ids, token)
                .ConfigureAwait(false);
        }

        private static bool IsApproved(EntityAnalysisModelHoldDecision request, List<EntityApprovalRow> approvals)
        {
            var version = request.Version.GetValueOrDefault(1);
            var rows = approvals.Where(w => w.EntityId == request.Id).ToList();

            return !EntityApprovalResolver.IsRejected(rows, version) &&
                   EntityApprovalResolver.EffectiveVersion(rows, version) == version;
        }

        private static List<string> ApproversOf(EntityAnalysisModelHoldDecision request,
            IEnumerable<EntityApprovalRow> approvals)
        {
            return
            [
                .. approvals
                    .Where(w => w.EntityId == request.Id && w.EntityVersion == request.Version.GetValueOrDefault(1)
                                                         && w.State == EntityApprovalState.Approved)
                    .Select(s => s.CreatedUser)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
            ];
        }

        private PaymentHoldRequestDto RequestDto(EntityAnalysisModelHoldDecision request, ResponseHold hold,
            List<EntityApprovalRow> rows, int required)
        {
            var version = request.Version.GetValueOrDefault(1);
            var rejected = EntityApprovalResolver.IsRejected(rows, version);
            var status = HoldDecisionStatusResolver.Resolve(request.Id, hold, rejected, IsApproved(request, rows));
            var approvers = ApproversOf(request, rows);
            var maker = IsMaker(request);
            var mayRequest = permissionValidation.Validate(requestPermissions) &&
                             (maker || permissionValidation.Landlord);

            return new PaymentHoldRequestDto
            {
                Id = request.Id,
                Version = version,
                ActionId = request.ActionId.GetValueOrDefault(),
                Reason = request.Reason,
                Maker = request.CreatedUser,
                CreatedDate = ToOffset(request.CreatedDate),
                StatusId = (int)status,
                Approvers = approvers,
                ApprovalsRequired = IsApproved(request, rows)
                    ? EntityApprovalResolver.RequiredApprovals(rows, version)
                    : required,
                Note = rows.Where(w => w.EntityVersion == version).Select(s => s.Note)
                    .FirstOrDefault(f => !string.IsNullOrWhiteSpace(f)),
                CanApprove = status == HoldDecisionRequestStatus.AwaitingApproval &&
                             permissionValidation.Validate(approvePermissions) &&
                             (!maker || permissionValidation.Landlord) &&
                             !approvers.Contains(userName, StringComparer.OrdinalIgnoreCase),
                CanApply = status == HoldDecisionRequestStatus.ApprovedNotApplied &&
                           permissionValidation.Validate(applyPermissions),
                CanRetract = status != HoldDecisionRequestStatus.Applied && mayRequest,
                CanResubmit = status == HoldDecisionRequestStatus.Rejected && mayRequest
            };
        }

        private bool IsMaker(EntityAnalysisModelHoldDecision request)
        {
            return string.Equals(request.CreatedUser, userName, StringComparison.OrdinalIgnoreCase);
        }

        private void EnsureMaker(EntityAnalysisModelHoldDecision request)
        {
            if (IsMaker(request) || permissionValidation.Landlord)
            {
                return;
            }

            throw new ForbiddenException(strings[PaymentHoldResources.NotMaker], requestPermissions);
        }

        private static PaymentHoldResultDto Result(EntityAnalysisModelHoldDecision request,
            HoldDecisionRequestStatus status)
        {
            return new PaymentHoldResultDto
            {
                Id = request.Id,
                Version = request.Version.GetValueOrDefault(1),
                StatusId = (int)status
            };
        }

        private static DateTimeOffset? ToOffset(DateTime? value)
        {
            return value.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                : null;
        }

        private NotFoundException NotFound(string operation)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{operation}: model, held payment or request not found user={userName}");
            }

            return new NotFoundException(strings[PaymentHoldResources.NotFound]);
        }

        private void EnsurePermitted(string operation, int[] specifications)
        {
            if (permissionValidation.Validate(specifications))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{operation}: permission denied user={userName} " +
                         $"specs=[{string.Join(",", specifications)}]");
            }

            throw new ForbiddenException(strings[PaymentHoldResources.PermissionDenied], specifications);
        }

        private void Observe(OperationScope op, string operation, Exception ex)
        {
            var outcome = ex switch
            {
                ForbiddenException or EntityApprovalForbiddenException => "forbidden",
                DtoValidationException => "invalid",
                NotFoundException => "not_found",
                HoldStateException => "not_held",
                NoReleaseHookException => "no_hook",
                HoldHookException => "hook_failed",
                RequestConflictException or ApprovalRefusedException => "refused",
                OperationCanceledException => "cancelled",
                _ => null
            };

            if (outcome != null)
            {
                op.Outcome(outcome);

                return;
            }

            op.Error(ex);
            log.Error($"{Area}.{operation}: unexpected failure user={userName}", ex);
        }
    }
}