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

using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Agents.Basic.Models;
using Jube.AskJooby.Agents.Exceptions;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.DataCache.Interfaces;
using Jube.AskJooby.Drift;
using Jube.AskJooby.Prompts;
using Jube.AskJooby.Tools.Export.Interfaces;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Guidance;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Jube.AskJooby.Tools.Cache;
using Jube.AskJooby.Tools.Delegation;
using Jube.AskJooby.Tools.Health;
using Jube.AskJooby.Tools.History.Interfaces;
using Jube.AskJooby.Tools.Memory.Interfaces;
using Jube.AskJooby.Tools.Rag.Interfaces;
using Jube.AskJooby.Tools.ScriptExecution.Interfaces;
using Jube.AskJooby.Tools.SqlQuery.Interfaces;
using Jube.AskJooby.Tools.SystemContext;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Agents
{
    public static class AgentFactory
    {
        public const string DefaultModel = "deepseek-flash";

        public static async Task<(AIAgent Agent, string RunId)> CreateAsync(
            string agentType, IChatClient chatClient, IRagClient rag, IMemoryClient memory,
            IConversationHistoryClient history, string task, int depth, RunContext context,
            ISqlQueryClient? sqlQuery = null, IToolResultCache? cache = null, IFileExportClient? export = null,
            IScriptExecutionClient? scriptExecution = null, CancellationToken token = default)
        {
            if (!AgentDefinitions.All.TryGetValue(agentType, out var definition))
            {
                throw new ArgumentException(
                    $"Unknown agent type '{agentType}'. Known types: {string.Join(", ", AgentDefinitions.All.Keys)}");
            }

            if (!AgentDefinitions.IsPermitted(definition.RequiredPermissions, context.HasPermission,
                    definition.RequiresLandlord, context.IsLandlord))
            {
                throw new AgentPermissionDeniedException(agentType);
            }

            var runId = context.Recorder is null
                ? Guid.NewGuid().ToString()
                : await context.Recorder.StartRunAsync(agentType, depth, context.ParentRunId, task, token)
                    .ConfigureAwait(false);

            var effectiveBudget = context.TokenBudget is null || context.AgentTokenBudget <= 0
                ? context.TokenBudget
                : new CompositeTokenBudget(context.TokenBudget,
                    new TokenBudget(context.AgentTokenBudget));

            var budgetedChatClient = effectiveBudget is null
                ? chatClient
                : new TokenBudgetChatClient(chatClient, effectiveBudget);

            var loggedChatClient = context.Recorder is null
                ? budgetedChatClient
                : new PersistedChatClient(budgetedChatClient, context.Recorder, runId,
                    context.RecordPromptPrefixHash);

            loggedChatClient = new InlineThinkChatClient(loggedChatClient);
            loggedChatClient = new ProviderMarkupChatClient(loggedChatClient);

            var planning = context.Planning ?? PlanningOptions.Default;
            var planOwner = depth == 0
                ? null
                : AgentDefinitions.HierarchyDomainOf.GetValueOrDefault(agentType, agentType);
            var hasPlanTool = context is { AllowDelegation: true, TurnActivity: not null };
            var canPlan = hasPlanTool && planning.Mode != PlanMode.Off;

            var resumeBrief = depth == 0 ? context.Resume : null;

            var anchorsPlan = canPlan && planning.Anchor != AnchorMode.Off && (depth == 0 || planOwner == agentType);
            var anchorsResume = resumeBrief is not null && hasPlanTool;

            if (context.TurnActivity is { } anchorLedger && (anchorsPlan || anchorsResume))
            {
                loggedChatClient = new TurnAnchorChatClient(loggedChatClient, anchorLedger, planning, planOwner,
                    depth == 0, resumeBrief?.PriorAsk ?? task, context.Governor,
                    depth == 0 ? context.Recorder : null, runId, resumeBrief);
            }

            if (canPlan && depth == 0 && planning.PlanningCallThinking && !context.EnableThinking)
            {
                loggedChatClient = new PlanningThinkingChatClient(loggedChatClient, context.ThinkingEffort,
                    context.ThinkingDialect);
            }

            if (context.GuidanceExchange is not null && context.ConversationId is not null)
            {
                loggedChatClient = new GuidanceInjectingChatClient(
                    loggedChatClient, context.GuidanceExchange, context.ConversationId, runId,
                    agentType, context.DelegationChannel);
            }

            var childContext = context.WithParent(runId);

            var toolArgs = new AgentToolFactoryArgs(
                rag, memory, history, chatClient, depth, childContext, sqlQuery, cache, export,
                agentType, context.ChartRenderer, context.DemoDatasets, context.WorkflowProgress,
                scriptExecution);

            var toolDefinitions = definition.ToolsFactory(toolArgs)
                .Where(tool => AgentDefinitions.IsPermitted(tool.RequiredPermissions, context.HasPermission,
                    tool.RequiresLandlord, context.IsLandlord))
                .ToList();

            var systemContextTool = new SystemContextTool(context.PageContext);

            toolDefinitions.Add(new AgentToolDefinition(
                AIFunctionFactory.Create(systemContextTool.DescribeSystemContext), [],
                ToolResultProvenance.CallerSupplied));

            if (context.Governor is { HealthEnabled: true } healthGovernor)
            {
                toolDefinitions.Add(new AgentToolDefinition(
                    AIFunctionFactory.Create(new CheckTurnHealthTool(healthGovernor).CheckTurnHealth), [],
                    ToolResultProvenance.PlatformGenerated));
            }

            if (definition.RequiresPreservationSnapshot && context.PreservationSnapshotTool is { } snapshotTool
                                                        && AgentDefinitions.IsPermitted(
                                                            snapshotTool.RequiredPermissions, context.HasPermission,
                                                            snapshotTool.RequiresLandlord, context.IsLandlord)
                                                        && toolDefinitions.All(tool =>
                                                            tool.Function.Name != snapshotTool.Function.Name))
            {
                toolDefinitions.Add(snapshotTool);
            }

            var canDelegate = context.AllowDelegation && depth < context.MaxDepth
                                                      && definition.AllowedDelegates?.Count != 0;

            IReadOnlyDictionary<string, AgentDefinition> availableSpecialists =
                new Dictionary<string, AgentDefinition>();

            if (cache is not null)
            {
                var cacheAssembledTableTool = new CacheAssembledTableTool(cache);
                toolDefinitions.Add(new AgentToolDefinition(
                    AIFunctionFactory.Create(cacheAssembledTableTool.CacheAssembledTable), [],
                    ToolResultProvenance.PlatformGenerated));
            }

            if (context.AllowDelegation)
            {
                switch (depth)
                {
                    case 0 when context.TurnActivity is { } turnActivity:
                        toolDefinitions.Add(new AgentToolDefinition(
                            AIFunctionFactory.Create(new PlanTool(turnActivity, null, planning, context.Recorder,
                                runId, context.DelegationChannel).WritePlan), [],
                            ToolResultProvenance.PlatformGenerated));
                        break;
                    case >= 1 when context.TurnActivity is { } stableTurn:
                        toolDefinitions.Add(new AgentToolDefinition(
                            AIFunctionFactory.Create(new PlanTool(stableTurn, planOwner, planning).WritePlan), [],
                            ToolResultProvenance.PlatformGenerated));
                        break;
                }
            }

            if (canDelegate)
            {
                var candidates = AgentDefinitions.Available(context.HasPermission, context.IsLandlord)
                    .Where(pair => pair.Key != agentType);

                if (definition.AllowedDelegates is not null)
                {
                    candidates = candidates.Where(pair => definition.AllowedDelegates.Contains(pair.Key));
                }

                availableSpecialists = candidates.ToDictionary(pair => pair.Key, pair => pair.Value);

                var spawnAgentTool = new SpawnAgentTool(
                    chatClient, rag, memory, history, depth, childContext, sqlQuery, cache, export,
                    scriptExecution, agentType);

                toolDefinitions.Add(new AgentToolDefinition(
                    AIFunctionFactory.Create(spawnAgentTool.SpawnAgent), [],
                    ToolResultProvenance.DelegateReport));
                toolDefinitions.Add(new AgentToolDefinition(
                    AIFunctionFactory.Create(spawnAgentTool.SpawnAgents), [],
                    ToolResultProvenance.DelegateReport));
            }

            loggedChatClient = new ToolCallAndResultGuardChatClient(
                loggedChatClient, context.GuardRejectionLedger, context.IsLandlord, context.AgentGuardRules,
                context.TurnAsk, definition.ScreensReplyTopic,
                AgentGuardToolProvenance.UnscreenedResultTools(toolDefinitions));

            if (context.Governor is not null)
            {
                loggedChatClient = new GovernedChatClient(
                    loggedChatClient, context.Governor, context.DelegationChannel,
                    AgentStreamNarrator.DescribeAgentLabel(agentType));
            }

            var tools = toolDefinitions.Select(tool =>
                {
                    var function = tool.Function;

                    if (tool is { RequiresSnapshot: true, SkipsApproval: false } &&
                        context.AutoSnapshot is { } autoSnapshot)
                    {
                        function = new SnapshotOnWriteAiFunction(function, autoSnapshot, context.DelegationChannel,
                            AgentStreamNarrator.DescribeAgentLabel(agentType));
                    }

                    if (tool is { RequiresSnapshot: true, SkipsApproval: false } &&
                        context.ApprovalGate is { } approvalGate)
                    {
                        function = new ApprovalGatedAiFunction(function, approvalGate);
                    }

                    return function;
                })
                .ToList();

            var reachedSpawnDepthCeiling = context.AllowDelegation && depth >= context.MaxDepth
                                                                   && definition.AllowedDelegates?.Count != 0;

            if (context.Recorder is not null)
            {
                tools =
                [
                    .. tools.Select(tool => new PersistedAiFunction(tool, context.Recorder, runId))
                ];
            }

            if (effectiveBudget is not null || context.Governor is not null)
            {
                tools =
                [
                    .. tools.Select(tool =>
                        new BudgetedAiFunction(tool, effectiveBudget, context.TurnActivity,
                            context.Governor))
                ];
            }

            if (context.RepeatedTools is not null)
            {
                tools =
                [
                    .. tools.Select(tool =>
                        new RepeatSuppressingAiFunction(tool, context.RepeatedTools))
                ];
            }

            if (planning.Mode == PlanMode.Required && depth == 0 && context.TurnActivity is { } requiredLedger
                && hasPlanTool)
            {
                tools =
                [
                    .. tools.Select(tool =>
                        new PlanRequiringAiFunction(tool, requiredLedger, context.Recorder, runId))
                ];
            }

            if (context.Governor is not null)
            {
                var observed = context.Governor;

                tools = [.. tools.Select(tool => new DriftObservingAiFunction(tool, observed))];
            }

            tools = [.. tools.Select(tool => new SurfacedFailureAiFunction(tool))];

            tools = [.. tools.Select(tool => new ProviderMarkupAiFunction(tool))];

            var specialistDescriptions = availableSpecialists.ToDictionary(
                pair => pair.Key, pair => DescribeSpecialist(pair.Value));

            var promptAdditions = context.PromptAdditions?
                .Where(addition => PromptAdditionScopes.AppliesToAgent(addition.Scope, agentType))
                .Select(addition => addition.Body)
                .ToList();

            var instructions =
                InstructionsBuilder.Build(definition.Instructions, depth, specialistDescriptions, promptAdditions,
                    reachedSpawnDepthCeiling ? context.MaxDepth : null, context.PageContext, canPlan);

            var options = new HarnessAgentOptions
            {
                Name = agentType,
                HarnessInstructions = instructions,
                ChatOptions = new ChatOptions
                {
                    Tools = [.. tools],
                    Temperature = context.Temperature,

                    MaxOutputTokens = context.MaxOutputTokens,

                    RawRepresentationFactory = ThinkingOptions.Factory(context.ThinkingDialect,
                        context.EnableThinking, context.ThinkingEffort, context.DisableThinkingExplicitly)
                },
                DisableWebSearch = true,
                DisableFileMemory = true,
                DisableTodoProvider = true,
                DisableAgentModeProvider = true,
                MaximumIterationsPerRequest = depth == 0
                    ? context.MaxIterationsPerRequest
                    : context.MaxIterationsPerChildRequest ?? context.MaxIterationsPerRequest
            };

            return (loggedChatClient.AsHarnessAgent(options, context.LoggerFactory), runId);
        }

        public static string DescribeSpecialist(AgentDefinition definition)
        {
            var summary = definition.DelegationSummary ?? definition.Instructions;

            return definition.AllowedDelegates is { Count: > 0 } ownDelegates
                ? $"{summary} Its own specialists: {string.Join(", ", ownDelegates)}."
                : summary;
        }
    }
}