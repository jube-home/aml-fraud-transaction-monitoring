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
using Jube.Data.Query;
using Jube.Data.Query.GetEntityApprovalSubjectByEntityIdQuery;
using Jube.Data.Query.GetModelApprovalRequirementsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ApprovalStepExecutor(Func<DbContext> contextFactory, IServiceProvider services, ILog log)
        : IStepExecutor
    {
        public const int MinimumApprovers = 1;
        public const int MaximumApprovers = 10;
        public const string Note = "Approved through a process.";

        public StepIdentityMode IdentityMode => StepIdentityMode.Initiator;

        public bool Handles(string topic)
        {
            return topic is ProcessTopicCatalogue.ApprovalApprove or ProcessTopicCatalogue.ApprovalReject;
        }

        public async Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            var variables = context.Task.Variables;

            if (Number(variables, "approvalKind") is not { } kindValue || Number(variables, "entityId") is not
                                                                           { } entity
                                                                       || Number(variables, "version") is not
                                                                           { } version
                                                                       || !Enum.IsDefined(typeof(EntityApprovalKind),
                                                                           (int)kindValue))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "The process has no change to approve.");
            }

            var kind = (EntityApprovalKind)(int)kindValue;

            await using var dbContext = contextFactory();

            var instance = await new ProcessInstanceRepository(dbContext, context.TenantRegistryId)
                .GetByEngineInstanceIdAsync(context.Task.ProcessInstanceId, token).ConfigureAwait(false);

            if (instance?.BusinessKey != ApprovalProcessService.BusinessKey(kind, (int)entity, (int)version))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "That change does not belong to this process.");
            }

            var maker = Text(variables, "maker");
            var required = Math.Clamp((int?)Number(variables, "requiredApprovers") ?? MinimumApprovers,
                MinimumApprovers, MaximumApprovers);

            var environment = Resolve<DynamicEnvironment.DynamicEnvironment>();
            var requirements = ApprovalRequirements.FromSettings(environment.AppSettings);

            var subject = await new GetEntityApprovalSubjectByEntityIdQuery(dbContext, context.TenantRegistryId)
                .ExecuteAsync(kind, (int)entity, token).ConfigureAwait(false);

            var modelRequired = subject is null
                ? requirements.For(kind)
                : (await new GetModelApprovalRequirementsQuery(dbContext, context.TenantRegistryId)
                    .ExecuteAsync(subject.ModelId, requirements, token).ConfigureAwait(false)).For(kind);

            var eligible = await EligibleAsync(dbContext, context, maker, token).ConfigureAwait(false);

            var needed = Math.Max(required, modelRequired);

            if (eligible.Count < needed)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.DecisionNotApproved,
                    $"The change needs {needed} reviewer(s) other than its maker who hold the approval permission; " +
                    $"{eligible.Count} found.");
            }

            try
            {
                if (context.Task.TopicName == ProcessTopicCatalogue.ApprovalReject)
                {
                    var reviewer = eligible[^1];

                    await new EntityApprovalService(dbContext, reviewer.User, context.TenantRegistryId,
                            reviewer.Permissions, log, requirements, Resolve<IServiceChangeBus>())
                        .RejectViaProcessAsync(kind, (int)entity, (int)version, GivenReason(variables), token)
                        .ConfigureAwait(false);

                    return Done("rejected");
                }

                foreach (var reviewer in eligible)
                {
                    try
                    {
                        await new EntityApprovalService(dbContext, reviewer.User, context.TenantRegistryId,
                                reviewer.Permissions, log, requirements, Resolve<IServiceChangeBus>())
                            .ApproveViaProcessAsync(kind, (int)entity, (int)version, Note, token)
                            .ConfigureAwait(false);
                    }
                    // codeql[cs/empty-catch-block]
                    catch (ApprovalRefusedException ex) when (AlreadyDone(ex))
                    {
                    }
                }

                return Done("approved");
            }
            catch (ApprovalRefusedException ex)
            {
                return StepOutcome.BpmnError(
                    ex.Message.Contains("no longer current", StringComparison.OrdinalIgnoreCase)
                        ? ProcessErrorCodes.DecisionStale
                        : ProcessErrorCodes.StepRefused, ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused, ex.Message);
            }
        }

        private static bool AlreadyDone(ApprovalRefusedException exception)
        {
            return exception.Message.Contains("already", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<List<(string User, PermissionValidation Permissions)>> EligibleAsync(
            DbContext dbContext, StepContext context, string? maker, CancellationToken token)
        {
            var completions = await new ProcessTaskCompletionRepository(dbContext, context.TenantRegistryId)
                .GetByProcessInstanceIdOrderByIdAsync(context.Task.ProcessInstanceId, token).ConfigureAwait(false);

            var rejecters = ProcessReviewOutcomes.Rejecters(completions, context.Task.Variables,
                StringComparer.OrdinalIgnoreCase);

            var completers = completions.Select(s => s.CompletedUser).ToList();

            var eligible = new List<(string, PermissionValidation)>();

            foreach (var user in completers.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.Equals(user, maker, StringComparison.OrdinalIgnoreCase) || rejecters.Contains(user))
                {
                    continue;
                }

                var permissions = await PermissionValidation.CreateAsync(dbContext, user, log, token)
                    .ConfigureAwait(false);

                if (permissions.ActiveUser && permissions.Validate([EntityApprovalService.AllowApprovalPermission]))
                {
                    eligible.Add((user, permissions));
                }
            }

            return eligible;
        }

        private T Resolve<T>()
        {
            return (T)(services.GetService(typeof(T))
                       ?? throw new InvalidOperationException($"{typeof(T).Name} is not available to the worker."));
        }

        private static string? GivenReason(IReadOnlyDictionary<string, ProcessVariable> variables)
        {
            if (variables.TryGetValue("reason", out var own) && !string.IsNullOrWhiteSpace(own.Raw))
            {
                return own.Raw.Trim();
            }

            return variables.Where(pair => pair.Key.EndsWith("_reason", StringComparison.Ordinal)
                                           && !string.IsNullOrWhiteSpace(pair.Value.Raw))
                .OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Value.Raw!.Trim())
                .FirstOrDefault();
        }

        private static string? Text(IReadOnlyDictionary<string, ProcessVariable> variables, string name)
        {
            return variables.TryGetValue(name, out var variable) ? variable.Raw : null;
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
            return StepOutcome.Completed(new Dictionary<string, object?> { ["approvalState"] = state });
        }
    }
}