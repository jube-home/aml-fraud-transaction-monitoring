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

using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseHold;
using Jube.Dto.Query.CaseWorkflowMacroExecution;
using Jube.Dto.Repository.Case;
using Jube.Dto.Repository.CaseNote;
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions;
using Jube.Service.Query.CaseHold;
using Jube.Service.Query.CaseWorkflowMacroExecution;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Case;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Service.Repository.CaseNote;
using Jube.Service.Repository.CaseWorkflowFormEntry;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using EngineJsonSerializationHelper = Jube.Engine.Helpers.JsonSerializationHelper;
using RequestRow = Jube.Data.Poco.CaseDecisionRequest;

namespace Jube.Service.Process
{
    public sealed class DecisionStepExecutor(Func<DbContext> contextFactory, IServiceProvider services, ILog log)
        : IStepExecutor
    {
        public const int ApproverPermission = 1;
        public const int MinimumApprovers = 1;
        public const int MaximumApprovers = 10;
        public const int MaximumReasonCharacters = 2_000;
        public const string DefaultRejection = "The request was not approved.";

        public StepIdentityMode IdentityMode => StepIdentityMode.Initiator;

        public bool Handles(string topic)
        {
            return topic is ProcessTopicCatalogue.DecisionApply or ProcessTopicCatalogue.DecisionReject
                or ProcessTopicCatalogue.DecisionExpire;
        }

        public async Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            var requestId = Number(context.Task.Variables, "requestId");

            if (requestId is null)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "The process has no decision request to act on.");
            }

            await using var dbContext = contextFactory();

            var requests = new CaseDecisionRequestRepository(dbContext, context.Identity.UserName);
            var row = await requests.GetByIdTenantRegistryIdAsync(requestId.Value, context.TenantRegistryId, token)
                .ConfigureAwait(false);

            if (row is null || !await BelongsToInstanceAsync(dbContext, row, context, token).ConfigureAwait(false))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "That decision request does not belong to this process.");
            }

            return context.Task.TopicName switch
            {
                ProcessTopicCatalogue.DecisionApply => await ApplyAsync(dbContext, requests, row, context, token)
                    .ConfigureAwait(false),
                ProcessTopicCatalogue.DecisionExpire => await SettleAsync(dbContext, requests, row, context,
                    CaseDecisionState.Expired, "No decision was made in time.", token).ConfigureAwait(false),
                _ => await SettleAsync(dbContext, requests, row, context, CaseDecisionState.Rejected,
                    DefaultRejection, token).ConfigureAwait(false)
            };
        }

        private async Task<StepOutcome> ApplyAsync(
            DbContext dbContext, CaseDecisionRequestRepository requests, RequestRow row, StepContext context,
            CancellationToken token)
        {
            if (row.StateId == (short)CaseDecisionState.Applied)
            {
                return Done("applied");
            }

            if (row.StateId != (short)CaseDecisionState.Pending)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.DecisionNotPending,
                    "The request is no longer pending, so it cannot be applied.");
            }

            var existing = await new CaseRepository(dbContext, row.Requester)
                .GetByIdActiveOnlyAsync(row.CaseId, token).ConfigureAwait(false);

            if (existing is null || !CaseDecisionFingerprint.Matches(existing, row.FingerprintJson))
            {
                await requests.TransitionAsync(row.Id, CaseDecisionState.Failed, row.Requester,
                    "The case changed after the request was made.", ProcessErrorCodes.DecisionStale, token)
                    .ConfigureAwait(false);
                await CaseDecisionNotice.SendAsync(dbContext, row, CaseDecisionState.Failed,
                    "The case changed after the request was made.", token).ConfigureAwait(false);

                return StepOutcome.BpmnError(ProcessErrorCodes.DecisionStale,
                    "The case changed after the request was made, so the request was not applied.");
            }

            var required = Math.Clamp((int?)Number(context.Task.Variables, "requiredApprovers") ?? MinimumApprovers,
                MinimumApprovers, MaximumApprovers);

            var approvers = await ApproversAsync(dbContext, row, context, token).ConfigureAwait(false);

            if (approvers.Count < required)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.DecisionNotApproved,
                    $"The request needs {required} approval(s) from people other than the requester who hold the " +
                    $"case permission; {approvers.Count} found.");
            }

            await using var claim = contextFactory();
            await claim.BeginTransactionAsync(token).ConfigureAwait(false);

            if (!await new CaseDecisionRequestRepository(claim, context.Identity.UserName)
                    .TransitionAsync(row.Id, CaseDecisionState.Applied, string.Join(", ", approvers), "Approved.",
                        null, token).ConfigureAwait(false))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.DecisionNotPending,
                    "The request is no longer pending, so it cannot be applied.");
            }

            try
            {
                using var origin = ProcessEventOrigin.Begin(context.Task.ProcessInstanceId);

                if (!await ApplyKindAsync(dbContext, row, token).ConfigureAwait(false))
                {
                    await claim.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
                    await requests.TransitionAsync(row.Id, CaseDecisionState.Failed, row.Requester,
                        "The stored request could not be read.", "payload_unreadable", token).ConfigureAwait(false);

                    return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                        "The stored request could not be read.");
                }
            }
            catch (ServiceException ex)
            {
                await claim.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
                await requests.TransitionAsync(row.Id, CaseDecisionState.Failed, row.Requester, ex.Message, ex.Code,
                    token).ConfigureAwait(false);
                await CaseDecisionNotice.SendAsync(dbContext, row, CaseDecisionState.Failed, ex.Message, token)
                    .ConfigureAwait(false);

                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused, ex.Message);
            }

            await claim.CommitTransactionAsync(CancellationToken.None).ConfigureAwait(false);

            return Done("applied");
        }

        private async Task<bool> ApplyKindAsync(DbContext dbContext, RequestRow row, CancellationToken token)
        {
            var localizers = Resolve<IStringLocalizerFactory>();
            var bus = Resolve<IServiceChangeBus>();
            var environment = Resolve<DynamicEnvironment.DynamicEnvironment>();
            var json = Resolve<EngineJsonSerializationHelper>();

            switch ((CaseDecisionKind)row.KindId)
            {
                case CaseDecisionKind.Close:
                case CaseDecisionKind.StatusMove:
                case CaseDecisionKind.Reopen:
                    {
                        var model = JsonConvert.DeserializeObject<CaseDto>(row.PayloadJson);

                        if (model is null)
                        {
                            return false;
                        }

                        model.Id = row.CaseId;

                        await (await CaseService.CreateAsync(dbContext, row.Requester, log, localizers, bus, environment,
                            json, token).ConfigureAwait(false)).ApplyDecidedAsync(model, token).ConfigureAwait(false);

                        return true;
                    }
                case CaseDecisionKind.HoldRelease:
                case CaseDecisionKind.HoldRefuse:
                    {
                        var model = JsonConvert.DeserializeObject<CaseHoldDecisionDto>(row.PayloadJson);

                        if (model is null)
                        {
                            return false;
                        }

                        model.CaseId = row.CaseId;

                        await (await CaseHoldService.CreateAsync(dbContext, row.Requester, log, localizers, bus,
                                environment, token).ConfigureAwait(false))
                            .ApplyDecidedAsync(row.KindId == (short)CaseDecisionKind.HoldRelease, model, token)
                            .ConfigureAwait(false);

                        return true;
                    }
                case CaseDecisionKind.Form:
                    {
                        var model = JsonConvert.DeserializeObject<CaseWorkflowFormEntryDto>(row.PayloadJson);

                        if (model is null)
                        {
                            return false;
                        }

                        model.CaseId = row.CaseId;

                        await (await CaseWorkflowFormEntryService.CreateAsync(dbContext, row.Requester, log, localizers,
                                bus, environment, json, token).ConfigureAwait(false))
                            .ApplyDecidedAsync(model, token).ConfigureAwait(false);

                        return true;
                    }
                case CaseDecisionKind.Note:
                    {
                        var model = JsonConvert.DeserializeObject<CaseNoteDto>(row.PayloadJson);

                        if (model is null)
                        {
                            return false;
                        }

                        model.CaseId = row.CaseId;

                        await (await CaseNoteService.CreateAsync(dbContext, row.Requester, log, localizers, bus,
                                environment, json, token).ConfigureAwait(false))
                            .ApplyDecidedAsync(model, token).ConfigureAwait(false);

                        return true;
                    }
                default:
                    {
                        var model = JsonConvert.DeserializeObject<CaseWorkflowMacroExecutionDto>(row.PayloadJson);

                        if (model is null)
                        {
                            return false;
                        }

                        model.CaseId = row.CaseId;

                        await (await CaseWorkflowMacroExecutionService.CreateAsync(dbContext, row.Requester, log,
                                localizers, bus, environment, json, token).ConfigureAwait(false))
                            .ApplyDecidedAsync(model, token).ConfigureAwait(false);

                        return true;
                    }
            }
        }

        private async Task<StepOutcome> SettleAsync(
            DbContext dbContext, CaseDecisionRequestRepository requests, RequestRow row, StepContext context,
            CaseDecisionState to, string defaultReason, CancellationToken token)
        {
            var word = to == CaseDecisionState.Expired ? "expired" : "rejected";

            if (row.StateId == (short)to)
            {
                return Done(word);
            }

            if (row.StateId != (short)CaseDecisionState.Pending)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.DecisionNotPending,
                    $"The request is no longer pending, so it cannot be {word}.");
            }

            var reason = GivenReason(context.Task.Variables) ?? defaultReason;

            if (reason.Length > MaximumReasonCharacters)
            {
                reason = reason[..MaximumReasonCharacters];
            }

            var decider = (await ReviewersAsync(dbContext, context, token).ConfigureAwait(false)).LastOrDefault()
                          ?? "process";

            if (await requests.TransitionAsync(row.Id, to, decider, reason, to == CaseDecisionState.Expired ? "expired" : null,
                    token).ConfigureAwait(false))
            {
                await CaseDecisionNotice.SendAsync(dbContext, row, to, reason, token).ConfigureAwait(false);
            }

            return Done(word);
        }

        private static string? GivenReason(IReadOnlyDictionary<string, ProcessVariable> variables)
        {
            if (variables.TryGetValue("reason", out var own) && !string.IsNullOrWhiteSpace(own.Raw))
            {
                return own.Raw.Trim();
            }

            var reviewer = variables
                .Where(pair => pair.Key.EndsWith("_reason", StringComparison.Ordinal)
                               && !string.IsNullOrWhiteSpace(pair.Value.Raw))
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Value.Raw!.Trim())
                .FirstOrDefault();

            return reviewer;
        }

        private static async Task<bool> BelongsToInstanceAsync(
            DbContext dbContext, RequestRow row, StepContext context, CancellationToken token)
        {
            if (row.ProcessInstanceId is null)
            {
                return false;
            }

            var instanceId = row.ProcessInstanceId.Value;

            var instance = await new ProcessInstanceRepository(dbContext, context.TenantRegistryId)
                .GetByIdAsync(instanceId, token).ConfigureAwait(false);

            return instance is not null && instance.EngineInstanceId == context.Task.ProcessInstanceId;
        }

        private static async Task<List<string>> ReviewersAsync(
            DbContext dbContext, StepContext context, CancellationToken token)
        {
            var completions = await new ProcessTaskCompletionRepository(dbContext, context.TenantRegistryId)
                .GetByProcessInstanceIdOrderByIdAsync(context.Task.ProcessInstanceId, token).ConfigureAwait(false);

            return completions.Select(s => s.CompletedUser).ToList();
        }

        private async Task<List<string>> ApproversAsync(
            DbContext dbContext, RequestRow row, StepContext context, CancellationToken token)
        {
            var completions = await new ProcessTaskCompletionRepository(dbContext, context.TenantRegistryId)
                .GetByProcessInstanceIdOrderByIdAsync(context.Task.ProcessInstanceId, token).ConfigureAwait(false);

            var rejecters = ProcessReviewOutcomes.Rejecters(completions, context.Task.Variables,
                StringComparer.Ordinal);

            var candidates = completions.Select(s => s.CompletedUser)
                .Where(user => !string.Equals(user, row.Requester, StringComparison.Ordinal)
                               && !rejecters.Contains(user))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var approvers = new List<string>();

            foreach (var user in candidates)
            {
                var permissions = await PermissionValidation.CreateAsync(dbContext, user, log, token)
                    .ConfigureAwait(false);

                if (permissions.ActiveUser && permissions.Validate([ApproverPermission]))
                {
                    approvers.Add(user);
                }
            }

            return approvers;
        }

        private T Resolve<T>()
        {
            return (T)(services.GetService(typeof(T))
                       ?? throw new InvalidOperationException($"{typeof(T).Name} is not available to the worker."));
        }

        private static long? Number(IReadOnlyDictionary<string, ProcessVariable> variables, string name)
        {
            return variables.TryGetValue(name, out var variable)
                   && long.TryParse(variable.Raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;
        }

        private static StepOutcome Done(string state)
        {
            return StepOutcome.Completed(new Dictionary<string, object?> { ["requestState"] = state });
        }
    }
}
