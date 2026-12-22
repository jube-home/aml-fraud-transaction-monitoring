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
using CaseRow = Jube.Data.Poco.Case;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Process.Abstractions.Models;
using Jube.Data.Query.GetCaseHoldTransactionsQuery;
using Jube.Data.Repository;
using Jube.Data.Query.MarkCaseRiskRecheckQuery;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseHold;
using Jube.Resources;
using Jube.Service.Process;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.CaseHold;
using Jube.Service.Observability;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.Service.Query.CaseHold.Models;
using Jube.Service.Query.PaymentHold;
using Jube.Service.Query.PaymentHold.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Service.Security;
using Jube.Validations.Query.CaseHold;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.CaseHold
{
    public sealed class CaseHoldService
    {
        private const string Area = "CaseHold";
        private static readonly int[] permissions = [1];
        private static readonly int[] decisionPermissions = [68];
        private readonly ILog auditLog;
        private readonly CaseRepository caseRepository;
        private readonly CaseWorkflowRepository caseWorkflowRepository;
        private readonly PaymentHoldCore core;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly CaseHoldDecisionDtoValidator validator;

        private CaseHoldService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, PaymentHoldCore core)
        {
            this.dbContext = dbContext;
            this.core = core;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            caseRepository = new CaseRepository(dbContext, userName);
            caseWorkflowRepository = new CaseWorkflowRepository(dbContext, userName);
            validator = new CaseHoldDecisionDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static IReadOnlyList<int> RequiredDecisionPermissions => decisionPermissions;

        public static Task<CaseHoldService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                dynamicEnvironment, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseHoldService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseHoldResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{Area}.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseHoldResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{Area}.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseHoldResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseHoldService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog, serviceChangeBus, strings,
                new PaymentHoldCore(dbContext, userName, resolvedTenantRegistryId.Value, log, stringLocalizerFactory,
                    dynamicEnvironment));
        }

        [Description("Lists the payments held, declined, released or refused on the transactions of a case: every " +
                     "archived transaction of the case's model that shares the case's key and carries a hold, " +
                     "overdue holds first and then most recent first, up to 50. Each row says the state of the hold, the response elevation " +
                     "range that stamped it, when its hold period and the payment hold diary of the case fall due, who decided and " +
                     "why, the messages sent about it with their outcomes, and the release hook that would " +
                     "release it. The case must be visible to the caller's roles. Nothing is changed.")]
        [ServiceOperation("CaseHoldList", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseHoldDto>> ListAsync(
            [Description("Server-assigned identifier of the case to list the holds of.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.List", permissions);

                var existingCase = await caseRepository.GetByIdActiveOnlyAsync(caseId, token).ConfigureAwait(false) ??
                                   throw NotFound(Area + ".List");

                var holds = await LoadAsync(existingCase, token).ConfigureAwait(false);
                op.Rows(holds.Count);

                var now = DateTimeOffset.UtcNow;

                return
                [
                    .. holds.Select(s => s.Dto)
                        .OrderByDescending(o => IsOverdue(o, now))
                        .ThenBy(o => IsOverdue(o, now) ? o.DueDate : null)
                ];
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
                log.Error($"{Area}.List: unexpected failure caseId={caseId} user={userName}", ex);
                throw;
            }
        }

        [Description("Releases a payment held on a transaction of a case: calls the release hook of the model " +
                     "that handles the transaction, and only when it answers exactly 200 records the " +
                     "payment as Released, with who, when, why and through which hook, in the Hold block of the " +
                     "archived transaction. Any other answer, or no handling hook, leaves the payment held and " +
                     "records the failed attempt. A reason is required, the case must not be locked by another " +
                     "user, and only a Held payment can be released. SIDE EFFECTS: one outbound HTTP call to " +
                     "the release hook, which moves money in the payment system, and, when the release hook " +
                     "enables it, an email or SMS to the destination it names; not idempotent.")]
        [ServiceOperation("CaseHoldRelease", OperationKind.Write, Idempotent = false)]
        public Task<CaseHoldDecisionResultDto> ReleaseAsync(
            [Description("The case, the held transaction and the reason for the release.")]
            CaseHoldDecisionDto? model,
            CancellationToken token = default)
        {
            return DecideAsync(true, model, "Release", true, token);
        }

        [Description("Refuses a payment held on a transaction of a case: records it as Refused, with who, when " +
                     "and why, in the Hold block of the archived transaction, calling the refuse URL of the " +
                     "release hook that handles the transaction when it has one, in which case only an answer " +
                     "of exactly 200 records the refusal. A reason is required, the case must not be locked by " +
                     "another user, and only a Held payment can be refused. SIDE EFFECTS: one outbound HTTP " +
                     "call when the release hook has a refuse URL, and an email or SMS when the release hook " +
                     "enables it; not idempotent.")]
        [ServiceOperation("CaseHoldRefuse", OperationKind.Write, Idempotent = false)]
        public Task<CaseHoldDecisionResultDto> RefuseAsync(
            [Description("The case, the held transaction and the reason for the refusal.")]
            CaseHoldDecisionDto? model,
            CancellationToken token = default)
        {
            return DecideAsync(false, model, "Refuse", true, token);
        }

        internal Task<CaseHoldDecisionResultDto> ApplyDecidedAsync(
            bool release, CaseHoldDecisionDto model, CancellationToken token = default)
        {
            return DecideAsync(release, model, release ? "Release" : "Refuse", false, token);
        }

        private async Task<CaseHoldDecisionResultDto> DecideAsync(bool release, CaseHoldDecisionDto? model,
            string operation, bool gated, CancellationToken token)
        {
            using var op = OperationScope.Start(Area, operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.{operation}", decisionPermissions);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    throw new DtoValidationException(results);
                }

                var existingCase = await caseRepository.GetByIdActiveOnlyAsync(model.CaseId, token)
                                       .ConfigureAwait(false) ??
                                   throw NotFound($"{Area}.{operation}");

                if (existingCase.Locked == 1 &&
                    !string.Equals(existingCase.LockedUser, userName, StringComparison.Ordinal))
                {
                    throw new CaseLockedException(strings[CaseHoldResources.CaseLocked]);
                }

                var holds = await LoadAsync(existingCase, token).ConfigureAwait(false);

                var held = holds.FirstOrDefault(f =>
                               f.Dto.EntityAnalysisModelInstanceEntryGuid ==
                               model.EntityAnalysisModelInstanceEntryGuid) ??
                           throw NotFound($"{Area}.{operation}");

                if (held.Dto.StateId != (int)ResponseHoldState.Held)
                {
                    throw new HoldStateException(strings[CaseHoldResources.NotHeld]);
                }

                var calls = held.Hook != null &&
                            !string.IsNullOrWhiteSpace(release ? held.Hook.ReleaseUrl : held.Hook.RefuseUrl);

                if (release && !calls)
                {
                    throw new NoReleaseHookException(strings[CaseHoldResources.NoReleaseHook]);
                }

                if (gated)
                {
                    var kind = release ? CaseDecisionKind.HoldRelease : CaseDecisionKind.HoldRefuse;
                    var gate = new CaseDecisionGate(dbContext, tenantRegistryId, userName, log,
                        ProcessChangeAnnouncer.For(serviceChangeBus));
                    var binding = await gate.FindHoldBindingAsync(kind, held.Hook?.Guid, existingCase.CaseWorkflowGuid,
                            token)
                        .ConfigureAwait(false);

                    if (binding is not null)
                    {
                        throw await gate.RequestAsync(kind, existingCase, model, binding,
                            new Dictionary<string, object?>
                            {
                                ["holdEntryGuid"] = model.EntityAnalysisModelInstanceEntryGuid.ToString(),
                                ["reason"] = model.Reason
                            }, token).ConfigureAwait(false);
                    }
                }

                var (update, failure, httpStatus) = await core.DecideAsync(new PaymentHoldCommand(release,
                    held.EntityAnalysisModelId, model.EntityAnalysisModelInstanceEntryGuid, held.Hook, held.Payload,
                    held.Dto.RangeName, held.Dto.Elevation, model.Reason!, userName, HoldDecisionOrigin.Case,
                    existingCase), token).ConfigureAwait(false);

                if (update.Archive != null)
                {
                    await caseRepository.UpdateArchiveJsonAsync(model.EntityAnalysisModelInstanceEntryGuid,
                        update.Archive.Json, token).ConfigureAwait(false);
                }

                if (failure != null)
                {
                    op.Outcome("hook_failed");

                    throw new HoldHookException(failure.Message, httpStatus);
                }

                if (update.Archive == null)
                {
                    throw NotFound($"{Area}.{operation}");
                }

                try
                {
                    await new MarkCaseRiskRecheckQuery(dbContext)
                        .ExecuteAsync([model.CaseId], CaseRiskTrigger.PaymentHold, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Error($"{Area}.{operation}: the risk of case {model.CaseId} could not be marked for " +
                              $"recheck user={userName}", ex);
                }

                op.Entity(model.CaseId);
                op.Version(update.Archive.Version.GetValueOrDefault());
                op.Updated();

                await ProcessEventEmitter.EmitCaseActivityAsync(dbContext, model.CaseId,
                    ProcessEventKind.CaseHoldDecided,
                    new Dictionary<string, object>
                    {
                        ["decision"] = release ? "released" : "refused",
                        ["holdState"] = (long)update.Hold!.StateId
                    }, userName, token).ConfigureAwait(false);

                if (log.IsInfoEnabled)
                {
                    log.Info($"{Area}.{operation}: caseId={model.CaseId} " +
                             $"entry={model.EntityAnalysisModelInstanceEntryGuid} hook={held.Hook?.Name} " +
                             $"status={httpStatus} user={userName}");
                }

                return new CaseHoldDecisionResultDto
                {
                    StateId = update.Hold!.StateId,
                    ReleaseHookName = held.Hook?.Name,
                    HttpStatus = httpStatus,
                    Version = update.Archive.Version.GetValueOrDefault()
                };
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
            catch (HoldStateException)
            {
                op.Outcome("not_held");
                throw;
            }
            catch (CaseLockedException)
            {
                op.Outcome("locked");
                throw;
            }
            catch (NoReleaseHookException)
            {
                op.Outcome("no_hook");
                throw;
            }
            catch (HoldHookException)
            {
                throw;
            }
            catch (Jube.Service.Exceptions.Repository.Case.DecisionPendingException)
            {
                op.Outcome("pending");
                throw;
            }
            catch (Jube.Service.Exceptions.Repository.Case.DecisionGateUnavailableException)
            {
                op.Outcome("refused");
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
                log.Error($"{Area}.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<List<HeldTransaction>> LoadAsync(CaseRow existingCase, CancellationToken token)
        {
            var workflow = await caseWorkflowRepository.GetByGuidAsync(existingCase.CaseWorkflowGuid, token)
                .ConfigureAwait(false);

            if (workflow?.EntityAnalysisModelId == null)
            {
                return [];
            }

            var caseKey = await new ArchiveKeyFieldResolver(dbContext).ResolveAsync(
                    workflow.EntityAnalysisModelId.Value, existingCase.CaseKey, existingCase.CaseKeyValue, token: token)
                .ConfigureAwait(false);

            var rows = await new GetCaseHoldTransactionsQuery(dbContext).ExecuteAsync(
                workflow.EntityAnalysisModelId.Value, tenantRegistryId,
                existingCase.EntityAnalysisModelInstanceEntryGuid, caseKey.Predicate, token).ConfigureAwait(false);

            var hooks = await core.HooksAsync(workflow.EntityAnalysisModelId.Value, token).ConfigureAwait(false);

            DateTimeOffset? deadline =
                existingCase is
                    { Diary: 1, DiaryTypeId: (byte)CaseDiaryType.PaymentHold, DiaryDate: { } diaryDate }
                    ? new DateTimeOffset(DateTime.SpecifyKind(diaryDate, DateTimeKind.Utc))
                    : null;

            var held = rows
                .Select(row => (Row: row, Hold: ResponseHoldJson.Read(row.Json)))
                .Where(w => w.Hold != null)
                .Select(s =>
                {
                    var row = s.Row;
                    var hold = s.Hold!;
                    var payload = PaymentHoldHooks.PayloadOf(row.Json);
                    var hook = hold.StateId == (int)ResponseHoldState.Held
                        ? PaymentHoldHooks.Select(hooks, payload)
                        : null;

                    return new HeldTransaction(new CaseHoldDto
                    {
                        EntityAnalysisModelInstanceEntryGuid = row.EntityAnalysisModelInstanceEntryGuid,
                        EntryKeyValue = row.EntryKeyValue,
                        ReferenceDate = row.ReferenceDate.HasValue
                            ? new DateTimeOffset(DateTime.SpecifyKind(row.ReferenceDate.Value, DateTimeKind.Utc))
                            : null,
                        StateId = hold.StateId,
                        RangeName = hold.RangeName,
                        RangeMinimum = hold.RangeMinimum,
                        RangeMaximum = hold.RangeMaximum,
                        Elevation = hold.Elevation,
                        StampedDate = new DateTimeOffset(DateTime.SpecifyKind(hold.StampedDate, DateTimeKind.Utc)),
                        DeadlineDate = hold.StateId == (int)ResponseHoldState.Held ? deadline : null,
                        Decision = hold.Decision,
                        Legs = hold.Legs,
                        ReleaseHookName = hook?.Name,
                        RefuseCallsHook = !string.IsNullOrWhiteSpace(hook?.RefuseUrl),
                        DueDate = hold.DueDate.HasValue
                            ? new DateTimeOffset(hold.DueDate.Value.ToUniversalTime())
                            : null
                    }, hook, payload, workflow.EntityAnalysisModelId.Value);
                })
                .ToList();

            return held;
        }

        private static bool IsOverdue(CaseHoldDto hold, DateTimeOffset now)
        {
            return hold.StateId == (int)ResponseHoldState.Held && hold.DueDate < now;
        }

        private NotFoundException NotFound(string op)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: case or held payment not found user={userName}");
            }

            return new NotFoundException(strings[CaseHoldResources.NotFound]);
        }

        private void EnsurePermitted(string op, int[] specs)
        {
            if (permissionValidation.Validate(specs))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", specs)}]");
            }

            throw new ForbiddenException(strings[CaseHoldResources.PermissionDenied], specs);
        }
    }
}