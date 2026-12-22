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

using Jube.Validations.Repository.CaseDecisionRequest;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.CaseDecisionRequest;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Poco = Jube.Data.Poco.CaseDecisionRequest;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    public sealed class CaseDecisionRequestService
    {
        public const int CasePermission = 1;
        public const int AdministerPermission = 84;
        public const int MaximumPayloadCharacters = CaseDecisionRequestCreateDtoValidator.MaxPayloadJsonLength;
        public const int MaximumReasonCharacters = CaseDecisionRequestWithdrawDtoValidator.MaxReasonLength;
        public const int MaximumRows = 200;

        private static readonly int[] casePermissions = [CasePermission];

        private readonly ILog auditLog;
        private readonly CaseRepository caseRepository;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly CaseDecisionRequestRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly CaseDecisionRequestCreateDtoValidator createValidator;
        private readonly CaseDecisionRequestWithdrawDtoValidator withdrawValidator;

        private CaseDecisionRequestService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.strings = strings;
            createValidator = new CaseDecisionRequestCreateDtoValidator(strings);
            withdrawValidator = new CaseDecisionRequestWithdrawDtoValidator(strings);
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

        public static Task<CaseDecisionRequestService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseDecisionRequestService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseDecisionRequestResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseDecisionRequest.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseDecisionRequestResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseDecisionRequest.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseDecisionRequestResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseDecisionRequestService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the decisions on cases that were asked for and are being driven to a final state by a " +
                     "process rather than taking effect at once, newest first: what was asked (close, status move, " +
                     "reopen, payment hold release or refusal, form, macro, note), by whom, and whether it is pending, " +
                     "applied, rejected, expired, failed or withdrawn. Optionally for one case, one state or one " +
                     "kind. Only cases the caller can see. Read-only.")]
        [ServiceOperation("CaseDecisionRequestList", OperationKind.Read, Idempotent = true)]
        public Task<List<CaseDecisionRequestDto>> ListAsync(
            [Description("Optional case id.")] int? caseId,
            [Description("Optional state: 1 pending, 2 applied, 3 rejected, 4 expired, 5 failed, 6 withdrawn.")]
            int? state,
            [Description(
                "Optional kind: 1 close, 2 status move, 3 reopen, 4 hold release, 5 hold refusal, 6 form, 7 macro, 8 note.")]
            int? kind,
            CancellationToken token = default)
        {
            return RunAsync("List", casePermissions, async op =>
            {
                if (state is not null && !Enum.IsDefined(typeof(CaseDecisionState), state.Value))
                {
                    throw Invalid("CaseDecisionRequest.List", nameof(state), CaseDecisionRequestResources.StateInvalid,
                        "StateInvalid");
                }

                if (kind is not null && !Enum.IsDefined(typeof(CaseDecisionKind), kind.Value))
                {
                    throw Invalid("CaseDecisionRequest.List", nameof(kind), CaseDecisionRequestResources.KindInvalid,
                        "KindInvalid");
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
                          ?? throw new NotFoundException(
                              string.Format(strings[CaseDecisionRequestResources.NotFound], id));

                op.Entity((int)Math.Min(id, int.MaxValue));

                return CaseDecisionRequestMapper.ToDto(row);
            });
        }

        [Description("Returns one case decision request with the process deciding it: its diagram, the steps " +
                     "it has been through, the people who completed its tasks and the step it is waiting at. " +
                     "Reports whether the engine could be reached.")]
        [ServiceOperation("CaseDecisionRequestGetDetail", OperationKind.Read, Idempotent = true)]
        public Task<CaseDecisionRequestDetailDto> GetDetailAsync(
            [Description("Numeric identifier of the decision request.")]
            long id,
            CancellationToken token = default)
        {
            return RunAsync("Detail", casePermissions, async op =>
            {
                var row = await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(
                              string.Format(strings[CaseDecisionRequestResources.NotFound], id));

                var detail = new CaseDecisionRequestDetailDto { Request = CaseDecisionRequestMapper.ToDto(row) };

                op.Entity((int)Math.Min(id, int.MaxValue));

                if (row.ProcessInstanceId is null)
                {
                    return detail;
                }

                var instanceId = row.ProcessInstanceId.Value;

                var instance = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(instanceId, token).ConfigureAwait(false);

                if (instance is null)
                {
                    return detail;
                }

                var version = await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetByIdAsync(instance.DefinitionVersionId, token).ConfigureAwait(false);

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
                        .GetNamesByDefinitionKeysAsync([instance.DefinitionKey], token).ConfigureAwait(false))
                    .GetValueOrDefault(instance.DefinitionKey);
                detail.VersionNumber = version?.VersionNumber ?? 0;
                detail.DiagramXml = version?.Content;

                if (string.IsNullOrEmpty(instance.EngineInstanceId))
                {
                    return detail;
                }

                detail.Reviewers = CaseDecisionRequestMapper.ToReviewerDtos(
                    await new ProcessTaskCompletionRepository(dbContext, tenantRegistryId)
                        .GetByProcessInstanceIdOrderByIdAsync(instance.EngineInstanceId, token).ConfigureAwait(false));

                var engine = ProcessServiceRegistry.Engine;

                if (engine is null)
                {
                    return detail;
                }

                try
                {
                    detail.Activities =
                    [
                        .. (await engine.GetActivityHistoryAsync(instance.EngineInstanceId, token)
                            .ConfigureAwait(false)).Select(a => new ProcessInstanceActivityDto
                        {
                            ActivityId = a.ActivityId, Name = a.ActivityName, Type = a.ActivityType,
                            Cancelled = a.Cancelled, StartTime = a.StartTime, EndTime = a.EndTime
                        })
                    ];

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

        [Description("Lists the decision requests still waiting for a process to decide them (a case close, a " +
                     "status move, a payment hold release and so on), with who asked and when they expire. " +
                     "Approving is a human act no tool performs.")]
        [ServiceOperation("CaseDecisionRequestListWaiting", OperationKind.Read, Idempotent = true)]
        public Task<List<CaseDecisionRequestWaitingDto>> ListWaitingAsync(CancellationToken token = default)
        {
            return RunAsync("ListWaiting", casePermissions, async op =>
            {
                var rows = await repository.GetPendingOrderByCreatedDateAsync(MaximumRows, token).ConfigureAwait(false);

                var caseIds = rows.Select(r => r.CaseId).Distinct().ToList();
                var instanceIds = rows.Where(r => r.ProcessInstanceId != null).Select(r => r.ProcessInstanceId!.Value)
                    .Distinct().ToList();

                var caseKeys = await caseRepository.GetByIdsAsync(caseIds, token).ConfigureAwait(false);

                var instances = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .GetByIdsAsync(instanceIds, token).ConfigureAwait(false);

                var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                    .GetNamesByDefinitionKeysAsync([.. instances.Select(i => i.DefinitionKey)], token)
                    .ConfigureAwait(false);

                var approvers = new CaseDecisionApprovers(dbContext, tenantRegistryId);
                var result = new List<CaseDecisionRequestWaitingDto>(rows.Count);

                foreach (var row in rows)
                {
                    var item = new CaseDecisionRequestWaitingDto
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

                await EnsureValidAsync("Create", () => createValidator.ValidateAsync(model, token))
                    .ConfigureAwait(false);

                var payload = (model.PayloadJson ?? string.Empty).Trim();

                var existing = await caseRepository.GetByIdActiveOnlyAsync(model.CaseId, token).ConfigureAwait(false)
                               ?? throw new NotFoundException(strings[CaseDecisionRequestResources.CaseNotFound]);

                if (existing.Locked == 1 && !string.Equals(existing.LockedUser, userName, StringComparison.Ordinal))
                {
                    throw new ConflictException(strings[CaseDecisionRequestResources.CaseLocked]);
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
                            ?? throw new ConflictException(strings[CaseDecisionRequestResources.AlreadyPending]);

                op.Entity((int)Math.Min(saved.Id, int.MaxValue));
                op.Created();

                return CaseDecisionRequestMapper.ToDto(saved);
            });
        }

        [Description("Withdraws a decision request the caller made while it is still waiting, with a reason, " +
                     "so the process stops deciding it.")]
        [ServiceOperation("CaseDecisionRequestWithdraw", OperationKind.Write)]
        public Task<CaseDecisionRequestDto> WithdrawAsync(
            [Description("The withdrawal: the numeric id of the request and the reason, at most 2000 characters.")]
            CaseDecisionRequestWithdrawDto? model, CancellationToken token = default)
        {
            return RunAsync("Withdraw", casePermissions, async op =>
            {
                ArgumentNullException.ThrowIfNull(model);

                await EnsureValidAsync("Withdraw", () => withdrawValidator.ValidateAsync(model, token))
                    .ConfigureAwait(false);

                var reason = model.Reason?.Trim();

                var row = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(
                              string.Format(strings[CaseDecisionRequestResources.NotFound], model.Id));

                if (!string.Equals(row.Requester, userName, StringComparison.Ordinal)
                    && !permissionValidation.HoldsAll([AdministerPermission]))
                {
                    throw new ForbiddenException(strings[CaseDecisionRequestResources.WithdrawNotPermitted],
                        [AdministerPermission]);
                }

                if (!await repository.TransitionAsync(row.Id, CaseDecisionState.Withdrawn, userName,
                        string.IsNullOrEmpty(reason) ? null : reason, null, token).ConfigureAwait(false))
                {
                    throw new ConflictException(strings[CaseDecisionRequestResources.NotPending]);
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

            var engineInstanceId = (await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                .GetByIdAsync(instanceId, token).ConfigureAwait(false))?.EngineInstanceId;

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
                EnsurePermitted($"CaseDecisionRequest.{operation}", required);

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
            catch (DtoValidationException)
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

            throw new ForbiddenException(strings[CaseDecisionRequestResources.PermissionDenied], required);
        }

        private async Task EnsureValidAsync(string op, Func<Task<ValidationResult>> validation)
        {
            var results = await validation().ConfigureAwait(false);

            if (results.IsValid)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"CaseDecisionRequest.{op}: validation failed user={userName} " +
                         $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
            }

            throw new DtoValidationException(results);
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
    }
}