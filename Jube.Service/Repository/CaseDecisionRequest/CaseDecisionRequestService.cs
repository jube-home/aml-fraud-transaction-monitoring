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

using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Poco = Jube.Data.Poco.CaseDecisionRequest;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    public sealed class CaseDecisionRequestService
    {
        public const int CasePermission = 1;
        public const int AdministerPermission = 84;
        public const int MaximumPayloadCharacters = 65_536;
        public const int MaximumReasonCharacters = 2_000;
        public const int MaximumRows = 200;

        private static readonly int[] casePermissions = [CasePermission];

        private readonly ILog auditLog;
        private readonly CaseRepository caseRepository;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly CaseDecisionRequestRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private CaseDecisionRequestService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            repository = new CaseDecisionRequestRepository(dbContext, userName);
            caseRepository = new CaseRepository(dbContext, userName);
        }

        public static IReadOnlyList<int> RequiredPermissions => casePermissions;

        public static Task<CaseDecisionRequestService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, serviceChangeBus, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseDecisionRequestService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseDecisionRequestService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus);
        }

        [Description("Lists the decisions on cases that were asked for and are being driven to a final state by a " +
                     "process rather than taking effect at once, newest first: what was asked (close, status move, " +
                     "reopen, payment hold release or refusal, form, macro, note), by whom, and whether it is pending, " +
                     "applied, rejected, expired, failed or withdrawn. Optionally for one case, one state or one " +
                     "kind. Only cases the caller can see. Read-only.")]
        [ServiceOperation("CaseDecisionRequestList", OperationKind.Read, Idempotent = true)]
        public Task<List<CaseDecisionRequestDto>> ListAsync(
            [Description("Optional case id.")] int? caseId,
            [Description("Optional state: 1 pending, 2 applied, 3 rejected, 4 expired, 5 failed, 6 withdrawn.")] int? state,
            [Description("Optional kind: 1 close, 2 status move, 3 reopen, 4 hold release, 5 hold refusal, 6 form, 7 macro, 8 note.")] int? kind,
            CancellationToken token = default)
        {
            return RunAsync("List", casePermissions, async op =>
            {
                if (state is not null && !Enum.IsDefined(typeof(CaseDecisionState), state.Value))
                {
                    throw new ValidationException("State must be from 1 to 6.");
                }

                if (kind is not null && !Enum.IsDefined(typeof(CaseDecisionKind), kind.Value))
                {
                    throw new ValidationException("Kind must be from 1 to 8.");
                }

                var rows = await repository.ListAsync(caseId, (short?)state, (short?)kind, MaximumRows, token)
                    .ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(CaseDecisionRequestMapper.ToDto).ToList();
            });
        }

        [Description("Returns one decision request with exactly what it would apply, who asked, its state and the " +
                     "process instance driving it. Only for cases the caller can see. Read-only.")]
        [ServiceOperation("CaseDecisionRequestGet", OperationKind.Read, Idempotent = true)]
        public Task<CaseDecisionRequestDto> GetAsync(
            [Description("The request id.")] long id, CancellationToken token = default)
        {
            return RunAsync("Get", casePermissions, async op =>
            {
                var row = await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                          ?? throw new NotFoundException($"There is no decision request {id}.");

                op.Entity((int)Math.Min(id, int.MaxValue));

                return CaseDecisionRequestMapper.ToDto(row);
            });
        }

        public Task<CaseDecisionRequestDetailDto> GetDetailAsync(long id, CancellationToken token = default)
        {
            return RunAsync("Detail", casePermissions, async op =>
            {
                var row = await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                          ?? throw new NotFoundException($"There is no decision request {id}.");

                var detail = new CaseDecisionRequestDetailDto { Request = CaseDecisionRequestMapper.ToDto(row) };

                op.Entity((int)Math.Min(id, int.MaxValue));

                if (row.ProcessInstanceId is null)
                {
                    return detail;
                }

                var instanceId = row.ProcessInstanceId.Value;

                var instance = await dbContext.ProcessInstance
                    .Where(w => w.Id == instanceId && w.TenantRegistryId == tenantRegistryId)
                    .FirstOrDefaultAsync(token).ConfigureAwait(false);

                if (instance is null)
                {
                    return detail;
                }

                var version = await dbContext.ProcessDefinitionVersion
                    .Where(w => w.Id == instance.DefinitionVersionId && w.Deleted == 0).FirstOrDefaultAsync(token).ConfigureAwait(false);

                detail.StepName = instance.CurrentStepName;
                detail.WaitingOnKind = instance.WaitingOnKindId;
                detail.WaitingOnName = instance.WaitingOnName;
                detail.WaitingSince = instance.WaitingSince;

                if (row.StateId == (short)CaseDecisionState.Pending)
                {
                    var approvers = await new CaseDecisionApprovers(dbContext, tenantRegistryId)
                        .ResolveAsync(row, instance, userName, token).ConfigureAwait(false);

                    detail.ApproversKnown = approvers.Known;
                    detail.ApproverCount = approvers.Count;
                    detail.Approvers = [.. approvers.Names];
                    detail.RequesterIsOnlyApprover = approvers.RequesterIsOnlyApprover;
                    detail.ViewerCanApprove = approvers.ViewerCanApprove;
                }

                detail.DefinitionKey = instance.DefinitionKey;
                detail.DefinitionName = (await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                    .NamesByKeysAsync([instance.DefinitionKey], token).ConfigureAwait(false))
                    .GetValueOrDefault(instance.DefinitionKey);
                detail.VersionNumber = version?.VersionNumber ?? 0;
                detail.DiagramXml = version?.Content;

                if (string.IsNullOrEmpty(instance.EngineInstanceId))
                {
                    return detail;
                }

                detail.Reviewers = await dbContext.ProcessTaskCompletion
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                                && w.ProcessInstanceId == instance.EngineInstanceId)
                    .OrderBy(o => o.Id)
                    .Select(s => new CaseDecisionReviewerDto
                    { User = s.CompletedUser, Date = s.AcknowledgedDate ?? s.StartedDate })
                    .ToListAsync(token).ConfigureAwait(false);

                var engine = ProcessServiceRegistry.Engine;

                if (engine is null)
                {
                    return detail;
                }

                try
                {
                    detail.Activities = [.. (await engine.GetActivityHistoryAsync(instance.EngineInstanceId, token)
                        .ConfigureAwait(false)).Select(a => new ProcessActivityDto
                    {
                        ActivityId = a.ActivityId, Name = a.ActivityName, Type = a.ActivityType,
                        Canceled = a.Canceled, StartTime = a.StartTime, EndTime = a.EndTime
                    })];

                    detail.EngineReachable = true;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseDecisionRequest.Detail: the engine could not be asked about request {id} " +
                                 $"({ex.GetType().Name}).");
                    }
                }

                return detail;
            });
        }

        public Task<List<CaseDecisionWaitingDto>> ListWaitingAsync(CancellationToken token = default)
        {
            return RunAsync("ListWaiting", casePermissions, async op =>
            {
                var rows = await repository.ListPendingAsync(MaximumRows, token).ConfigureAwait(false);

                var caseIds = rows.Select(r => r.CaseId).Distinct().ToList();
                var instanceIds = rows.Where(r => r.ProcessInstanceId != null).Select(r => r.ProcessInstanceId!.Value)
                    .Distinct().ToList();

                var caseKeys = await dbContext.Case.Where(w => caseIds.Contains(w.Id))
                    .Select(s => new { s.Id, s.CaseKeyValue }).ToListAsync(token).ConfigureAwait(false);

                var instances = await dbContext.ProcessInstance
                    .Where(w => w.TenantRegistryId == tenantRegistryId && instanceIds.Contains(w.Id))
                    .ToListAsync(token).ConfigureAwait(false);

                var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                    .NamesByKeysAsync([.. instances.Select(i => i.DefinitionKey)], token).ConfigureAwait(false);

                var approvers = new CaseDecisionApprovers(dbContext, tenantRegistryId);
                var result = new List<CaseDecisionWaitingDto>(rows.Count);

                foreach (var row in rows)
                {
                    var item = new CaseDecisionWaitingDto
                    {
                        Id = row.Id,
                        CaseId = row.CaseId,
                        CaseKeyValue = caseKeys.FirstOrDefault(c => c.Id == row.CaseId)?.CaseKeyValue,
                        Kind = row.KindId,
                        Requester = row.Requester,
                        CreatedDate = row.CreatedDate,
                        ExpiresDate = row.ExpiresDate
                    };

                    var instance = row.ProcessInstanceId is { } id ? instances.FirstOrDefault(i => i.Id == id) : null;

                    if (instance is not null)
                    {
                        item.DefinitionKey = instance.DefinitionKey;
                        item.DefinitionName = names.GetValueOrDefault(instance.DefinitionKey);
                        item.StepName = instance.CurrentStepName;
                        item.WaitingOnKind = instance.WaitingOnKindId;
                        item.WaitingOnName = instance.WaitingOnName;
                        item.WaitingSince = instance.WaitingSince;
                        item.HasIncident = instance.HasIncident;

                        var resolved = await approvers.ResolveAsync(row, instance, userName, token)
                            .ConfigureAwait(false);

                        item.ApproversKnown = resolved.Known;
                        item.ApproverCount = resolved.Count;
                        item.RequesterIsOnlyApprover = resolved.RequesterIsOnlyApprover;
                    }

                    result.Add(item);
                }

                op.Rows(result.Count);

                return result;
            });
        }

        public Task<CaseDecisionRequestDto> CreatePendingAsync(
            CaseDecisionRequestCreateDto? model, CancellationToken token = default)
        {
            return RunAsync("Create", casePermissions, async op =>
            {
                ArgumentNullException.ThrowIfNull(model);

                if (!Enum.IsDefined(typeof(CaseDecisionKind), model.Kind))
                {
                    throw new ValidationException("Kind must be from 1 to 8.");
                }

                var payload = model.PayloadJson?.Trim() ?? string.Empty;

                if (payload.Length is 0 or > MaximumPayloadCharacters)
                {
                    throw new ValidationException(
                        $"The payload must be 1 to {MaximumPayloadCharacters} characters of JSON.");
                }

                try
                {
                    if (JToken.Parse(payload) is not JObject)
                    {
                        throw new ValidationException("The payload must be a JSON object.");
                    }
                }
                catch (JsonReaderException)
                {
                    throw new ValidationException("The payload is not valid JSON.");
                }

                var existing = await caseRepository.GetByIdActiveOnlyAsync(model.CaseId, token).ConfigureAwait(false)
                               ?? throw new NotFoundException("There is no such case for you to act on.");

                if (existing.Locked == 1 && !string.Equals(existing.LockedUser, userName, StringComparison.Ordinal))
                {
                    throw new ConflictException("The case is locked by another user.");
                }

                var fingerprint = CaseDecisionFingerprint.Of(existing);

                var saved = await repository.InsertPendingAsync(new Poco
                {
                    TenantRegistryId = tenantRegistryId,
                    CaseId = model.CaseId,
                    KindId = (short)model.Kind,
                    PayloadJson = payload,
                    FingerprintJson = fingerprint,
                    Requester = userName
                }, token).ConfigureAwait(false)
                            ?? throw new ConflictException(
                                $"A {((CaseDecisionKind)model.Kind).ToString().ToLowerInvariant()} request is already pending on this case.");

                op.Entity((int)Math.Min(saved.Id, int.MaxValue));
                op.Created();

                return CaseDecisionRequestMapper.ToDto(saved);
            });
        }

        public Task<CaseDecisionRequestDto> WithdrawAsync(
            CaseDecisionRequestWithdrawDto? model, CancellationToken token = default)
        {
            return RunAsync("Withdraw", casePermissions, async op =>
            {
                ArgumentNullException.ThrowIfNull(model);

                var reason = model.Reason?.Trim();

                if (reason is { Length: > MaximumReasonCharacters })
                {
                    throw new ValidationException($"The reason must be up to {MaximumReasonCharacters} characters.");
                }

                var row = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false)
                          ?? throw new NotFoundException($"There is no decision request {model.Id}.");

                if (!string.Equals(row.Requester, userName, StringComparison.Ordinal)
                    && !permissionValidation.HoldsAll([AdministerPermission]))
                {
                    throw new ForbiddenException(
                        "Only the person who asked for a decision, or an administrator of process incidents, can withdraw it.",
                        [AdministerPermission]);
                }

                if (!await repository.TransitionAsync(row.Id, CaseDecisionState.Withdrawn, userName,
                        string.IsNullOrEmpty(reason) ? null : reason, null, token).ConfigureAwait(false))
                {
                    throw new ConflictException("The request is no longer pending, so it cannot be withdrawn.");
                }

                await CancelInstanceAsync(row, string.IsNullOrEmpty(reason) ? "withdrawn" : reason, token)
                    .ConfigureAwait(false);

                if (!string.Equals(row.Requester, userName, StringComparison.Ordinal))
                {
                    await CaseDecisionNotice.SendAsync(dbContext, row, CaseDecisionState.Withdrawn, reason, token)
                        .ConfigureAwait(false);
                }

                op.Entity((int)Math.Min(row.Id, int.MaxValue));
                op.Updated();

                return CaseDecisionRequestMapper.ToDto(
                    await repository.GetByIdAsync(row.Id, token).ConfigureAwait(false) ?? row);
            });
        }

        private async Task CancelInstanceAsync(Poco row, string reason, CancellationToken token)
        {
            var engine = ProcessServiceRegistry.Engine;

            if (engine is null || row.ProcessInstanceId is null)
            {
                return;
            }

            var instanceId = row.ProcessInstanceId.Value;

            var engineInstanceId = await dbContext.ProcessInstance
                .Where(w => w.Id == instanceId && w.TenantRegistryId == tenantRegistryId)
                .Select(s => s.EngineInstanceId).FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (string.IsNullOrEmpty(engineInstanceId))
            {
                return;
            }

            try
            {
                await engine.CancelInstanceAsync(engineInstanceId, reason, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseDecisionRequest.Withdraw: request {row.Id} is withdrawn, but its process " +
                             $"instance could not be cancelled ({ex.GetType().Name}); it will find nothing to apply.");
                }
            }
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("CaseDecisionRequest", operation, userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                if (!permissionValidation.ActiveUser || !permissionValidation.Validate(required))
                {
                    throw new ForbiddenException("The permission needed for this is not held.", required);
                }

                return await action(op).ConfigureAwait(false);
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
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (ValidationException)
            {
                op.Outcome("invalid");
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
                log.Error($"CaseDecisionRequest.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }
    }
}
