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
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Query.AskJoobyAutomatedBudget;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Code.AskJooby
{
    public sealed class AskJoobyLlmPromptRunner(
        IServiceProvider serviceProvider,
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IStringLocalizerFactory localizers,
        IServiceChangeBus serviceChangeBus) : ILlmPromptRunner
    {
        public async Task<LlmPromptResult> RunAsync(LlmPromptRequest request, CancellationToken token)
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
                        $"AskJoobyLlmPromptRunner: the daily budget for process steps is spent for tenant {request.TenantRegistryId} ({budget.Describe()}); the step {request.CorrelationId} did not run.");
                }

                return new LlmPromptResult(LlmPromptStatus.BudgetExhausted,
                    $"The daily budget for automated Ask Jooby turns is spent ({budget.Describe()}), so the language model was not asked.",
                    new Dictionary<string, object>());
            }

            var service = await AskJoobyConversationServiceFactory.CreateAsync(dbContext, request.UserName,
                dynamicEnvironment, log, localizers, serviceChangeBus, chatClient, validationChatClient,
                embeddingGenerator, serviceProvider, token, true, true).ConfigureAwait(false);

            var conversation = await service
                .CreateAutomatedConversationAsync(AskJoobyConversationOrigin.ProcessStep, token).ConfigureAwait(false);

            var result = await service.SendDirectPromptAsync(conversation.Id, request.Prompt, request.Values,
                request.ResponseFormat == LlmStepExecutor.JsonFormat, token).ConfigureAwait(false);

            var outputs = new Dictionary<string, object> { ["conversationId"] = conversation.Id };

            if (result.RunId is not { } runId)
            {
                return new LlmPromptResult(result.Status, result.Text, outputs);
            }

            outputs["rootRunId"] = runId;

            var engineInstanceId = AskJoobyAgentTurnRunner.EngineInstanceIdOf(request.CorrelationId);

            var instance = engineInstanceId is null
                ? null
                : await new ProcessInstanceRepository(dbContext, request.TenantRegistryId)
                    .GetByEngineInstanceIdAsync(engineInstanceId, token).ConfigureAwait(false);

            if (instance is null)
            {
                return new LlmPromptResult(result.Status, result.Text, outputs);
            }

            await new AskJoobyRunRepository(dbContext)
                .SetProcessInstanceAsync(runId, instance.Id, token).ConfigureAwait(false);

            outputs["processInstanceId"] = instance.Id;

            return new LlmPromptResult(result.Status, result.Text, outputs);
        }

        private static LlmPromptResult Unavailable()
        {
            return new LlmPromptResult(LlmPromptStatus.Unavailable,
                "Ask Jooby is not switched on for this installation, so the language model cannot be asked.",
                new Dictionary<string, object>());
        }
    }
}