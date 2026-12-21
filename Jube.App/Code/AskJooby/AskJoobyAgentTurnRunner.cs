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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Query.AskJoobyAutomatedBudget;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Code.AskJooby
{
    public sealed class AskJoobyAgentTurnRunner(
        IServiceProvider serviceProvider,
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IStringLocalizerFactory localizers,
        IServiceChangeBus serviceChangeBus) : IAgentTurnRunner
    {
        public async Task<AgentTurnResult> RunAsync(AgentTurnRequest request, CancellationToken token)
        {
            if (!AskJoobyConversationServiceFactory.Flag(dynamicEnvironment, "EnableAskJooby"))
            {
                return Unavailable();
            }

            var chatClient = serviceProvider.GetService<IChatClient>();
            var validationChatClient = serviceProvider.GetKeyedService<IChatClient>("validation");
            var embeddingGenerator = serviceProvider.GetService<IEmbeddingGenerator<string, Embedding<float>>>();

            if (chatClient is null || validationChatClient is null || embeddingGenerator is null)
            {
                return Unavailable();
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var budgetSettings = await AskJoobyAutomatedBudgetService.SnapshotAsync(
                    serviceProvider.GetService<IAskJoobySettings>(), dynamicEnvironment, request.TenantRegistryId,
                    token)
                .ConfigureAwait(false);

            var budget = await new AskJoobyAutomatedBudgetService(dbContext).CheckAsync(request.TenantRegistryId,
                AskJoobyConversationOrigin.ProcessStep, budgetSettings, token).ConfigureAwait(false);

            if (budget.Spent)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"AskJoobyAgentTurnRunner: the daily budget for process agent steps is spent for tenant {request.TenantRegistryId} ({budget.Describe()}); the step {request.CorrelationId} did not run.");
                }

                return new AgentTurnResult(AgentTurnStatus.BudgetExhausted,
                    $"The daily budget for automated Ask Jooby turns is spent ({budget.Describe()}), so the agent step did not run.",
                    new Dictionary<string, object>());
            }

            var service = await AskJoobyConversationServiceFactory.CreateAsync(dbContext, request.UserName,
                dynamicEnvironment, log, localizers, serviceChangeBus, chatClient, validationChatClient,
                embeddingGenerator, serviceProvider, token, true, true).ConfigureAwait(false);

            var conversation = await service
                .CreateAutomatedConversationAsync(AskJoobyConversationOrigin.ProcessStep, token).ConfigureAwait(false);
            var streamed = new StringBuilder();
            var guarded = false;

            await foreach (var item in service.SendMessageAsync(conversation.Id, PromptOf(request),
                                   pinnedAgentType: request.AgentType, token: token)
                               .ConfigureAwait(false))
            {
                switch (item.Kind)
                {
                    case "Text":
                        streamed.Append(item.Text);

                        break;
                    case "Guard":
                        guarded = true;

                        break;
                    case "Error":
                        throw new InvalidOperationException(
                            $"Ask Jooby stopped the agent step with an error ({request.CorrelationId}).");
                }
            }

            var messages = await service.GetMessagesAsync(conversation.Id, token).ConfigureAwait(false);

            var reply = messages.LastOrDefault(w => w is { Kind: "Message", Role: "Assistant" })?.Text;
            var text = string.IsNullOrWhiteSpace(reply) ? streamed.ToString() : reply;

            var runRepository = new AskJoobyRunRepository(dbContext);

            var stopReason = (await runRepository.ListByConversationAsync(conversation.Id, token)
                    .ConfigureAwait(false))
                .OrderByDescending(r => r.Id).Select(r => r.StopReasonId).FirstOrDefault();

            var outputs = new Dictionary<string, object> { ["conversationId"] = conversation.Id };

            var root = await runRepository.GetLastRootByAskJoobyConversationIdAsync(conversation.Id,
                request.TenantRegistryId, token).ConfigureAwait(false);

            if (root is null)
            {
                return new AgentTurnResult(StatusOf(guarded, stopReason), text, outputs);
            }

            outputs["rootRunId"] = root.Id;

            var engineInstanceId = EngineInstanceIdOf(request.CorrelationId);

            var instance = engineInstanceId is null
                ? null
                : await new ProcessInstanceRepository(dbContext, request.TenantRegistryId)
                    .GetByEngineInstanceIdAsync(engineInstanceId, token).ConfigureAwait(false);

            if (instance is null)
            {
                return new AgentTurnResult(StatusOf(guarded, stopReason), text, outputs);
            }

            await runRepository.SetProcessInstanceAsync(root.Id, instance.Id, token).ConfigureAwait(false);

            outputs["processInstanceId"] = instance.Id;

            return new AgentTurnResult(StatusOf(guarded, stopReason), text, outputs);
        }

        public static string EngineInstanceIdOf(string correlationId)
        {
            const string prefix = "process:";

            if (!correlationId.StartsWith(prefix, StringComparison.Ordinal))
            {
                return null;
            }

            var rest = correlationId[prefix.Length..];
            var separator = rest.IndexOf(':', StringComparison.Ordinal);

            var id = separator < 0 ? rest : rest[..separator];

            return id.Length == 0 ? null : id;
        }

        public static string PromptOf(AgentTurnRequest request)
        {
            var builder = new StringBuilder();

            builder.Append("You are running as the step of a business process, acting as the ")
                .Append(request.AgentType).Append(" agent. Answer once and concisely; nobody can reply to you.")
                .Append("\n\n").Append(request.Prompt);

            if (!string.IsNullOrWhiteSpace(request.InputsJson))
            {
                builder.Append("\n\nInputs from the process (JSON):\n").Append(request.InputsJson);
            }

            return builder.ToString();
        }

        public static AgentTurnStatus StatusOf(bool guarded, byte? stopReason)
        {
            if (guarded || stopReason == (byte)AskJoobyRunStopReason.GuardBlock)
            {
                return AgentTurnStatus.GuardBlocked;
            }

            return stopReason switch
            {
                (byte)AskJoobyRunStopReason.WallClock or (byte)AskJoobyRunStopReason.Idle
                    or (byte)AskJoobyRunStopReason.Budget or (byte)AskJoobyRunStopReason.SpawnCap
                    or (byte)AskJoobyRunStopReason.ToolCap or (byte)AskJoobyRunStopReason.Depth
                    or (byte)AskJoobyRunStopReason.HandBackCap => AgentTurnStatus.BudgetExhausted,
                (byte)AskJoobyRunStopReason.SoftSteer or (byte)AskJoobyRunStopReason.IterationCap
                    or (byte)AskJoobyRunStopReason.LoopDetected => AgentTurnStatus.WrapUp,
                _ => AgentTurnStatus.Completed
            };
        }

        private static AgentTurnResult Unavailable()
        {
            return new AgentTurnResult(AgentTurnStatus.Unavailable,
                "Ask Jooby is not switched on for this installation, so an agent step cannot run.",
                new Dictionary<string, object>());
        }
    }
}