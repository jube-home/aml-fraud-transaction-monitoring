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
using FluentValidation.Results;
using Jube.CaseRisk.Analytics;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetCaseEligibleAnalystsQuery;
using Jube.Data.Query.GetCaseEventActorsByCaseWorkflowGuidQuery;
using Jube.Data.Query.GetLockedCasesByCaseWorkflowGuidQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseAnalytics;
using Jube.Dto.Query.CaseSupervision;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.CaseSupervision;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Query.CaseSupervision;
using log4net;
using Newtonsoft.Json;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.CaseSupervision
{
    public sealed class CaseSupervisionService
    {
        public const int BreakLockEventTypeId = 18;
        public const int AllocateLockEventTypeId = 14;
        public const int PeekEventTypeId = 16;
        public const int DefaultIdleMinutes = 120;
        public const int MaxStuckLocks = 200;
        public const int MaximumDays = 366;
        public const string TakeOverDedupePrefix = "takeover:";
        private static readonly int[] permissions = [18];
        private static readonly int[] takenEventTypes = [2, 6, CaseEventRepository.CaseTakenOverEventTypeId];
        private static readonly int[] filingApprovePermissions = [76];
        private static readonly int[] filingViewPermissions = [75, 76, 77];
        private readonly ILog auditLog;
        private readonly CaseSearchFilterRepository caseSearchFilterRepository;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private CaseSupervisionService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            caseSearchFilterRepository = new CaseSearchFilterRepository(dbContext, userName, tenantRegistryId);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseSupervisionService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseSupervisionService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseSupervisionResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException(strings[CaseSupervisionResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException(strings[CaseSupervisionResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseSupervisionService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Shows a supervisor what every analyst who can work a Case Workflow is holding and has done " +
                     "over a period: cases held now and how long the oldest has been held, cases taken, peeked " +
                     "at and closed, and the median time to close, plus how many open cases nobody holds. Needs " +
                     "the Read Write Case Workflow permission and a role granted the workflow.")]
        [ServiceOperation("CaseSupervisionWorkload", OperationKind.Read, Idempotent = true)]
        public async Task<CaseSupervisionDto> WorkloadAsync(CaseAnalyticsRequestDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseSupervision", "Workload", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(request);
                EnsurePermitted();
                await EnsureWorkflowAsync(request.CaseWorkflowGuid, token).ConfigureAwait(false);

                var end = request.To?.UtcDateTime ?? DateTime.UtcNow;
                var start = request.From?.UtcDateTime
                            ?? (end < DateTime.MinValue.AddDays(30) ? end : end.AddDays(-30));

                if (start >= end || (end - start).TotalDays > MaximumDays)
                {
                    throw new DtoValidationException(new ValidationResult(
                    [
                        new ValidationFailure(nameof(request.From),
                            strings[CaseSupervisionResources.PeriodInvalid]) { ErrorCode = "PeriodInvalid" }
                    ]));
                }

                var workflowGuid = request.CaseWorkflowGuid;
                var now = DateTime.UtcNow;

                var eligible = await EligibleAsync(workflowGuid, null, token).ConfigureAwait(false);

                var cases = new CaseRepository(dbContext);

                var holds = (await cases.GetByCaseWorkflowGuidLockedOpenOnlyAsync(workflowGuid, token)
                        .ConfigureAwait(false))
                    .Select(c => new { User = c.LockedUser!, c.LockedDate }).ToList();

                var unassigned = await cases.CountByCaseWorkflowGuidUnlockedOpenOnlyAsync(workflowGuid, token)
                    .ConfigureAwait(false);

                var events = await new GetCaseEventActorsByCaseWorkflowGuidQuery(dbContext)
                    .ExecuteAsync(workflowGuid, start, end, [.. takenEventTypes, PeekEventTypeId], token)
                    .ConfigureAwait(false);

                var closed = (await cases.GetByCaseWorkflowGuidClosedDateBetweenAsync(workflowGuid, start, end, token)
                        .ConfigureAwait(false))
                    .Select(c => new { User = c.ClosedUser!, c.CreatedDate, c.ClosedDate }).ToList();

                var names = eligible.Concat(holds.Select(h => h.User)).Concat(events.Select(e => e.User))
                    .Concat(closed.Select(c => c.User)).Where(n => !string.IsNullOrEmpty(n))
                    .Distinct(StringComparer.Ordinal).ToList();

                var rows = names.Select(name =>
                {
                    var mine = holds.Where(h => h.User == name).ToList();
                    var done = closed.Where(c => c.User == name && c.CreatedDate.HasValue && c.ClosedDate.HasValue)
                        .Select(c => Math.Max(0, (c.ClosedDate!.Value - c.CreatedDate!.Value).TotalMinutes)).ToList();

                    return new CaseSupervisionAnalystWorkloadDto
                    {
                        User = name,
                        Holding = mine.Count,
                        OldestHoldMinutes = mine.Any(h => h.LockedDate.HasValue)
                            ? Math.Max(0, (now - mine.Where(h => h.LockedDate.HasValue).Min(h => h.LockedDate!.Value))
                                .TotalMinutes)
                            : null,
                        Taken = events.Count(e => e.User == name && takenEventTypes.Contains(e.CaseEventTypeId)),
                        Peeks = events.Count(e => e.User == name && e.CaseEventTypeId == PeekEventTypeId),
                        Closed = closed.Count(c => c.User == name),
                        MedianResolutionMinutes = done.Count > 0 ? DistributionStats.Of(done).P50 : null
                    };
                }).OrderByDescending(r => r.Holding).ThenByDescending(r => r.Closed).ThenBy(r => r.User,
                    StringComparer.Ordinal).ToList();

                op.Rows(rows.Count);

                return new CaseSupervisionDto
                {
                    CaseWorkflowGuid = workflowGuid,
                    From = new DateTimeOffset(DateTime.SpecifyKind(start, DateTimeKind.Utc)),
                    To = new DateTimeOffset(DateTime.SpecifyKind(end, DateTimeKind.Utc)),
                    Unassigned = unassigned,
                    Held = holds.Count,
                    Analysts = rows
                };
            }
            catch (Exception ex) when (Classify(op, ex))
            {
                throw;
            }
        }

        [Description("Lists the open cases of a Case Workflow that have stayed locked to someone with no activity " +
                     "on them for at least the given minutes, longest idle first, capped at 200. Activity is " +
                     "any event on the case, or the lock itself when nothing has happened since.")]
        [ServiceOperation("CaseSupervisionStuckLocks", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseSupervisionStuckLockDto>> StuckLocksAsync(
            [Description("Guid of the Case Workflow.")]
            Guid caseWorkflowGuid,
            [Description("The minutes a lock must have been idle to be listed. Defaults to 120.")]
            int idleMinutes = DefaultIdleMinutes,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseSupervision", "StuckLocks", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted();
                await EnsureWorkflowAsync(caseWorkflowGuid, token).ConfigureAwait(false);

                var idle = Math.Clamp(idleMinutes, 1, 525_600);
                var now = DateTime.UtcNow;
                var cutoff = now.AddMinutes(-idle);

                var locked = await new GetLockedCasesByCaseWorkflowGuidQuery(dbContext)
                    .ExecuteAsync(caseWorkflowGuid, token).ConfigureAwait(false);

                var stuck = locked.Select(c => new
                {
                    Row = c,
                    Last = new[] { c.LastEvent, c.LockedDate }.Where(d => d.HasValue)
                        .Select(d => d!.Value).DefaultIfEmpty(c.CreatedDate ?? now).Max()
                }).Where(c => c.Last <= cutoff).OrderBy(c => c.Last).Take(MaxStuckLocks).ToList();

                var ids = stuck.Select(s => s.Row.Id).ToList();

                var assessments = ids.Count == 0
                    ? []
                    : await new CaseRiskAssessmentRepository(dbContext).GetLastByCaseIdsAsync(ids, token)
                        .ConfigureAwait(false);

                op.Rows(stuck.Count);

                return
                [
                    .. stuck.Select(s =>
                    {
                        var assessment = assessments.GetValueOrDefault(s.Row.Id);

                        return new CaseSupervisionStuckLockDto
                        {
                            CaseId = s.Row.Id,
                            CaseKey = s.Row.CaseKey,
                            CaseKeyValue = s.Row.CaseKeyValue,
                            StatusName = s.Row.StatusName,
                            LockedUser = s.Row.LockedUser,
                            LockedDate = s.Row.LockedDate.HasValue
                                ? new DateTimeOffset(DateTime.SpecifyKind(s.Row.LockedDate.Value, DateTimeKind.Utc))
                                : null,
                            LastActivityDate = new DateTimeOffset(DateTime.SpecifyKind(s.Last, DateTimeKind.Utc)),
                            IdleMinutes = Math.Max(0, (now - s.Last).TotalMinutes),
                            Priority = assessment?.Priority ?? 0,
                            Lane = assessment?.LaneId ?? 0
                        };
                    })
                ];
            }
            catch (Exception ex) when (Classify(op, ex))
            {
                throw;
            }
        }

        [Description("Releases the lock held on an open case so that anyone may take it, recording who broke it " +
                     "and why in the case journal. The case must be open and locked.")]
        [ServiceOperation("CaseSupervisionBreakLock", OperationKind.Write)]
        public async Task BreakLockAsync(CaseSupervisionBreakLockDto? model, CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseSupervision", "BreakLock", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted();
                Validate(await new CaseBreakLockDtoValidator(strings).ValidateAsync(model, token)
                    .ConfigureAwait(false));

                var existing = await GetCaseAsync(model.CaseId, token).ConfigureAwait(false);

                if (existing.ClosedStatusId is not (0 or 1))
                {
                    throw new ConflictException(strings[CaseSupervisionResources.CaseNotOpen]);
                }

                if (existing.Locked != 1)
                {
                    throw new ConflictException(strings[CaseSupervisionResources.CaseNotLocked]);
                }

                var holder = existing.LockedUser;

                var changed = await new CaseRepository(dbContext, tenantRegistryId)
                    .UpdateLockAsync(existing.Id, 1, holder, 0, null, null, token).ConfigureAwait(false);

                if (changed == 0)
                {
                    throw new ConflictException(strings[CaseSupervisionResources.CaseChanged]);
                }

                await new CaseEventRepository(dbContext, userName).InsertAsync(new CaseEvent
                {
                    CaseId = existing.Id,
                    CaseKey = existing.CaseKey,
                    CaseKeyValue = existing.CaseKeyValue,
                    CaseEventTypeId = BreakLockEventTypeId,
                    Before = holder,
                    After = string.IsNullOrWhiteSpace(model.Reason) ? null : model.Reason.Trim()
                }, token).ConfigureAwait(false);

                op.Entity(existing.Id);
                op.Subject(existing.Id);
                op.Updated();
            }
            catch (Exception ex) when (Classify(op, ex))
            {
                throw;
            }
        }

        [Description("Takes an open case from whoever holds it and locks it to the caller, recording the " +
                     "reason in the case journal. Use when a case is held by someone who cannot act on it and " +
                     "the caller means to work it; use CaseSupervisionReassign to hand it to another analyst " +
                     "instead. Returns who held it before.")]
        [ServiceOperation("CaseSupervisionTakeOver", OperationKind.Write)]
        public async Task<CaseSupervisionTakeOverResultDto> TakeOverAsync(
            [Description("The take-over request: the numeric case id and the reason it is being taken, required.")]
            CaseSupervisionTakeOverDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseSupervision", "TakeOver", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);

                if (!permissionValidation.Validate(permissions))
                {
                    throw new ForbiddenException(strings[CaseSupervisionResources.TakeOverPermissionDenied],
                        permissions);
                }

                Validate(await new CaseTakeOverDtoValidator(strings).ValidateAsync(model, token).ConfigureAwait(false));

                var existing = await GetCaseAsync(model.CaseId, token).ConfigureAwait(false);

                if (existing.ClosedStatusId is not (0 or 1))
                {
                    throw new ConflictException(strings[CaseSupervisionResources.TakeOverNotOpen]);
                }

                var holder = existing.Locked == 1 ? existing.LockedUser : null;

                if (string.IsNullOrEmpty(holder) || string.Equals(holder, userName, StringComparison.Ordinal))
                {
                    throw new ConflictException(strings[CaseSupervisionResources.TakeOverNothingToTake]);
                }

                var eligible = await EligibleAsync(existing.CaseWorkflowGuid, existing.CaseWorkflowStatusGuid, token)
                    .ConfigureAwait(false);

                if (!eligible.Contains(userName, StringComparer.Ordinal))
                {
                    throw new ConflictException(strings[CaseSupervisionResources.TakeOverNotEligible]);
                }

                var reason = model.Reason!.Trim();

                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

                try
                {
                    var changed = await new CaseRepository(dbContext)
                        .UpdateLockedUserAsync(existing.Id, holder, userName, DateTime.UtcNow, token)
                        .ConfigureAwait(false);

                    if (changed == 0)
                    {
                        throw new ConflictException(strings[CaseSupervisionResources.CaseChanged]);
                    }

                    var journal = await new CaseEventRepository(dbContext, userName).InsertAsync(new CaseEvent
                    {
                        CaseId = existing.Id,
                        CaseKey = existing.CaseKey,
                        CaseKeyValue = existing.CaseKeyValue,
                        CaseEventTypeId = CaseEventRepository.CaseTakenOverEventTypeId,
                        Before = holder,
                        After = reason
                    }, token).ConfigureAwait(false);

                    await new UserNotificationRepository(dbContext).InsertIfNewAsync(new UserNotification
                    {
                        Guid = Guid.NewGuid(),
                        TenantRegistryId = tenantRegistryId,
                        RecipientUser = holder,
                        KindId = (short)NotificationKind.CaseTakenOver,
                        PriorityId = (short)NotificationPriority.High,
                        CaseId = existing.Id,
                        ArgumentsJson = JsonConvert.SerializeObject(new
                        {
                            caseId = existing.Id,
                            user = userName,
                            reason
                        }),
                        ActorUser = userName,
                        DedupeKey = $"{TakeOverDedupePrefix}{journal.Id}",
                        CreatedDate = DateTime.UtcNow
                    }, token).ConfigureAwait(false);

                    await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                }
                catch
                {
                    await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                    throw;
                }

                op.Entity(existing.Id);
                op.Subject(existing.Id);
                op.Updated();

                return new CaseSupervisionTakeOverResultDto { PreviousHolder = holder };
            }
            catch (Exception ex) when (Classify(op, ex))
            {
                throw;
            }
        }

        [Description("Locks an open case to another analyst, whether it is held by someone now or free, recording " +
                     "the handover in the case journal. The analyst must be in the tenant, hold the Read Write " +
                     "Case permission and have a role granted both the workflow and the status the case is in, so " +
                     "that the case does not vanish from their view.")]
        [ServiceOperation("CaseSupervisionReassign", OperationKind.Write, Idempotent = true)]
        public async Task ReassignAsync(CaseSupervisionReassignDto? model, CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseSupervision", "Reassign", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted();
                Validate(await new CaseReassignDtoValidator(strings).ValidateAsync(model, token).ConfigureAwait(false));

                var existing = await GetCaseAsync(model.CaseId, token).ConfigureAwait(false);

                if (existing.ClosedStatusId is not (0 or 1))
                {
                    throw new ConflictException(strings[CaseSupervisionResources.CaseNotOpen]);
                }

                var target = model.ToUser!.Trim();

                var eligible = await EligibleAsync(existing.CaseWorkflowGuid, existing.CaseWorkflowStatusGuid, token)
                    .ConfigureAwait(false);

                if (!eligible.Contains(target, StringComparer.Ordinal))
                {
                    throw new DtoValidationException(new ValidationResult(
                    [
                        new ValidationFailure(nameof(CaseSupervisionReassignDto.ToUser),
                            strings[CaseSupervisionResources.AnalystNotEligible]) { ErrorCode = "AnalystNotEligible" }
                    ]));
                }

                var previous = existing.Locked == 1 ? existing.LockedUser : null;
                var wasLocked = existing.Locked;

                var changed = await new CaseRepository(dbContext, tenantRegistryId)
                    .UpdateLockAsync(existing.Id, wasLocked, existing.LockedUser, 1, target, DateTime.UtcNow, token)
                    .ConfigureAwait(false);

                if (changed == 0)
                {
                    throw new ConflictException(strings[CaseSupervisionResources.CaseChanged]);
                }

                await new CaseEventRepository(dbContext, userName).InsertAsync(new CaseEvent
                {
                    CaseId = existing.Id,
                    CaseKey = existing.CaseKey,
                    CaseKeyValue = existing.CaseKeyValue,
                    CaseEventTypeId = AllocateLockEventTypeId,
                    Before = previous,
                    After = target
                }, token).ConfigureAwait(false);

                op.Entity(existing.Id);
                op.Subject(existing.Id);
                op.Updated();
            }
            catch (Exception ex) when (Classify(op, ex))
            {
                throw;
            }
        }

        [Description("Places a case under legal hold, or lifts the hold, recording the reason in the case " +
                     "journal. Setting a state already in force changes nothing more. While a case is under " +
                     "hold the retention purge never removes the archived transaction it was raised from. Use " +
                     "CaseSupervisionGetLegalHold to read the state first.")]
        [ServiceOperation("CaseSupervisionSetLegalHold", OperationKind.Write, Idempotent = true)]
        public async Task SetLegalHoldAsync(
            [Description(
                "The legal hold request: the numeric case id, true to place the hold or false to lift it, and the reason (required when placing it).")]
            CaseSupervisionLegalHoldDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseSupervision", "LegalHold", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted();
                Validate(await new CaseLegalHoldDtoValidator(strings).ValidateAsync(model, token)
                    .ConfigureAwait(false));

                var existing = await GetCaseAsync(model.CaseId, token).ConfigureAwait(false);

                if (existing.LegalHold == 1 && !permissionValidation.Validate(filingApprovePermissions)
                                            && (IsFilingHold(existing)
                                                || await new CaseReportRepository(dbContext, tenantRegistryId)
                                                    .ExistsFiledByCaseIdAsync(existing.Id, token)
                                                    .ConfigureAwait(false)))
                {
                    throw new ConflictException(strings[CaseSupervisionResources.CaseChanged]);
                }

                var changed = await new CaseRepository(dbContext)
                    .UpdateLegalHoldAsync(existing.Id, (byte?)(model.Hold ? 1 : 0),
                        model.Hold ? model.Reason!.Trim() : null,
                        userName, DateTime.UtcNow, existing.LegalHold, existing.LegalHoldReason, token)
                    .ConfigureAwait(false);

                if (changed == 0)
                {
                    throw new ConflictException(strings[CaseSupervisionResources.CaseChanged]);
                }

                await new CaseEventRepository(dbContext, userName).InsertAsync(new CaseEvent
                {
                    CaseId = existing.Id,
                    CaseKey = existing.CaseKey,
                    CaseKeyValue = existing.CaseKeyValue,
                    CaseEventTypeId = model.Hold
                        ? CaseEventRepository.LegalHoldPlacedEventTypeId
                        : CaseEventRepository.LegalHoldLiftedEventTypeId,
                    After = model.Hold ? model.Reason!.Trim() : null
                }, token).ConfigureAwait(false);

                op.Entity(existing.Id);
                op.Subject(existing.Id);
                op.Updated();
            }
            catch (Exception ex) when (Classify(op, ex))
            {
                throw;
            }
        }

        [Description("Says whether a case is under legal hold, since when, and for what reason. Returns the " +
                     "state with the hold flag false when it is not held.")]
        [ServiceOperation("CaseSupervisionGetLegalHold", OperationKind.Read, Idempotent = true)]
        public async Task<CaseSupervisionLegalHoldStateDto> GetLegalHoldAsync(
            [Description("Numeric identifier of the case.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseSupervision", "GetLegalHold", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted();

                var existing = await GetCaseAsync(caseId, token).ConfigureAwait(false);

                op.Entity(existing.Id);

                if (existing.LegalHold == 1 && IsFilingHold(existing)
                                            && !permissionValidation.Validate(filingViewPermissions))
                {
                    return new CaseSupervisionLegalHoldStateDto
                        { Hold = true, Reason = null, User = null, Date = null };
                }

                return new CaseSupervisionLegalHoldStateDto
                {
                    Hold = existing.LegalHold == 1,
                    Reason = existing.LegalHold == 1 ? existing.LegalHoldReason : null,
                    User = existing.LegalHoldUser,
                    Date = existing.LegalHoldDate
                };
            }
            catch (Exception ex) when (Classify(op, ex))
            {
                throw;
            }
        }

        private async Task<Jube.Data.Poco.Case> GetCaseAsync(int caseId, CancellationToken token)
        {
            var existing = await new CaseRepository(dbContext, userName).GetByIdActiveOnlyAsync(caseId, token)
                .ConfigureAwait(false);

            return existing ?? throw new NotFoundException(strings[CaseSupervisionResources.NotFound]);
        }

        private Task<List<string>> EligibleAsync(Guid caseWorkflowGuid, Guid? statusGuid,
            CancellationToken token)
        {
            return new GetCaseEligibleAnalystsQuery(dbContext).ExecuteAsync(tenantRegistryId, caseWorkflowGuid,
                statusGuid, token);
        }

        private async Task EnsureWorkflowAsync(Guid caseWorkflowGuid, CancellationToken token)
        {
            if (await caseSearchFilterRepository.GetAccessibleCaseWorkflowIdAsync(caseWorkflowGuid, token)
                    .ConfigureAwait(false) == null)
            {
                throw new NotFoundException(strings[CaseSupervisionResources.WorkflowNotFound]);
            }
        }

        private static void Validate(ValidationResult result)
        {
            if (!result.IsValid)
            {
                throw new DtoValidationException(result);
            }
        }

        private bool Classify(OperationScope op, Exception ex)
        {
            switch (ex)
            {
                case ForbiddenException:
                    op.Outcome("forbidden");
                    break;
                case NotFoundException:
                    op.Outcome("not_found");
                    break;
                case DtoValidationException:
                    op.Outcome("invalid");
                    break;
                case ConflictException:
                    op.Outcome("conflict");
                    break;
                case OperationCanceledException:
                    op.Outcome("cancelled");
                    break;
                default:
                    op.Error(ex);
                    log.Error($"CaseSupervision: unexpected failure user={userName}", ex);
                    break;
            }

            return false;
        }

        private static bool IsFilingHold(Jube.Data.Poco.Case existing)
        {
            return string.Equals(existing.LegalHoldReason, Repository.CaseReport.CaseReportService.HoldReason,
                StringComparison.Ordinal);
        }

        private void EnsurePermitted()
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            throw new ForbiddenException(strings[CaseSupervisionResources.PermissionDenied], permissions);
        }
    }
}