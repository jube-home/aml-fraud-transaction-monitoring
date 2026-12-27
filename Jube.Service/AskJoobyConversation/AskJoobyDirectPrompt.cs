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

using System.Diagnostics;
using System.Globalization;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Prompts;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Jube.AskJooby.Settings;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Models;
using Jube.Service.AskJoobyConversation.Models;
using log4net;
using Microsoft.Extensions.AI;

namespace Jube.Service.AskJoobyConversation
{
    internal sealed class AskJoobyDirectPrompt(
        IChatClient chatClient,
        IRunRecorder recorder,
        AskJoobySettingsSnapshot settings,
        bool isLandlord,
        IReadOnlyList<AgentGuardRuleSetting> guardRules,
        IReadOnlyList<string> promptAdditions,
        Func<AskJoobyGuardFinding, CancellationToken, Task> recordRejection,
        Func<AskJoobyMessageRole, string, CancellationToken, Task> writeMessage,
        ILog log)
    {
        public const string AgentType = "DirectPrompt";
        public const int MaximumTaskCharacters = 200;

        private const string Blocked = "The safety guard blocked this request.";
        private const string Withheld = "The safety guard withheld the reply.";

        private const string OverBudget =
            "The answer used more than the token budget of one automated turn, so it was discarded.";

        private const string Unanswered = "The language model did not answer.";

        public async Task<AskJoobyDirectPromptResult> SendAsync(string prompt, IReadOnlyList<string> values, bool json,
            CancellationToken token)
        {
            foreach (var value in values)
            {
                var inValue = await AskJoobyInjectionGuard.CheckToolContentAsync(value, guardRules)
                    .ConfigureAwait(false);

                if (inValue is null)
                {
                    continue;
                }

                await recordRejection(inValue, token).ConfigureAwait(false);

                return new AskJoobyDirectPromptResult(LlmPromptStatus.GuardBlocked, Blocked, null);
            }

            var inPrompt = await AskJoobyInjectionGuard.CheckAsync(prompt, isLandlord, guardRules)
                .ConfigureAwait(false);

            if (inPrompt is not null)
            {
                await recordRejection(inPrompt, token).ConfigureAwait(false);

                return new AskJoobyDirectPromptResult(LlmPromptStatus.GuardBlocked, Blocked, null);
            }

            await writeMessage(AskJoobyMessageRole.User, prompt, token).ConfigureAwait(false);

            var task = prompt.Length <= MaximumTaskCharacters ? prompt : prompt[..MaximumTaskCharacters];
            var runId = await recorder.StartRunAsync(AgentType, 0, null, task, token).ConfigureAwait(false);
            var timer = Stopwatch.StartNew();

            try
            {
                return await AskAsync(runId, prompt, json, timer, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await recorder.CompleteRunAsync(runId, nameof(AskJoobyRunStatus.Cancelled), null,
                    timer.ElapsedMilliseconds, CancellationToken.None).ConfigureAwait(false);

                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyDirectPrompt: run {runId} failed with {ex.GetType().Name}.");

                await recorder.CompleteRunAsync(runId, nameof(AskJoobyRunStatus.Failed), null,
                    timer.ElapsedMilliseconds, CancellationToken.None).ConfigureAwait(false);

                return Result(LlmPromptStatus.Failed, Unanswered, runId);
            }
        }

        private async Task<AskJoobyDirectPromptResult> AskAsync(string runId, string prompt, bool json,
            Stopwatch timer, CancellationToken token)
        {
            using var client = new PersistedChatClient(chatClient, recorder, runId,
                settings.Flag("AskJoobyRecordPromptPrefixHash"));

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(settings.Int32("AskJoobyAgentIdleTimeoutSeconds")));

            var response = await client.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System, InstructionsBuilder.BuildDirect(promptAdditions)),
                new ChatMessage(ChatRole.User, prompt)
            ], Options(json), limit.Token).ConfigureAwait(false);

            if (OverTurnBudget(response.Usage, response.RawRepresentation))
            {
                return await EndAsync(runId, LlmPromptStatus.BudgetExhausted, OverBudget,
                    AskJoobyRunStopReason.Budget, timer, token).ConfigureAwait(false);
            }

            var answer = response.Text.Trim();

            if (answer.Length == 0)
            {
                await recorder.CompleteRunAsync(runId, nameof(AskJoobyRunStatus.Failed), null,
                    timer.ElapsedMilliseconds, token).ConfigureAwait(false);

                return Result(LlmPromptStatus.Failed, Unanswered, runId);
            }

            var inAnswer = await AskJoobyInjectionGuard.CheckOutputAsync(answer, isLandlord, guardRules, prompt)
                .ConfigureAwait(false);

            if (inAnswer is not null)
            {
                await recordRejection(inAnswer, token).ConfigureAwait(false);

                return await EndAsync(runId, LlmPromptStatus.GuardBlocked, Withheld,
                    AskJoobyRunStopReason.GuardBlock, timer, token).ConfigureAwait(false);
            }

            await writeMessage(AskJoobyMessageRole.Assistant, answer, token).ConfigureAwait(false);

            await recorder.CompleteRunAsync(runId, nameof(AskJoobyRunStatus.Completed), answer,
                timer.ElapsedMilliseconds, token).ConfigureAwait(false);

            await recorder.RecordStopReasonAsync(runId, (int)AskJoobyRunStopReason.Completed, token)
                .ConfigureAwait(false);

            return Result(LlmPromptStatus.Completed, answer, runId);
        }

        private async Task<AskJoobyDirectPromptResult> EndAsync(string runId, LlmPromptStatus status, string text,
            AskJoobyRunStopReason reason, Stopwatch timer, CancellationToken token)
        {
            await recorder.CompleteRunAsync(runId, nameof(AskJoobyRunStatus.Completed), text,
                timer.ElapsedMilliseconds, token).ConfigureAwait(false);

            await recorder.RecordStopReasonAsync(runId, (int)reason, token).ConfigureAwait(false);

            return Result(status, text, runId);
        }

        private ChatOptions Options(bool json)
        {
            var options = new ChatOptions
            {
                MaxOutputTokens = settings.Int32("AskJoobyMaxOutputTokens"),
                Temperature = (float?)settings.OptionalReal("AskJoobyTemperature"),
                ResponseFormat = json ? ChatResponseFormat.Json : null,
                RawRepresentationFactory = ThinkingOptions.Factory(
                    ThinkingDialects.Resolve(settings, "AskJoobyThinkingDialect"),
                    settings.Flag("AskJoobyEnableThinking"), settings.Int32("AskJoobyThinkingEffort"),
                    settings.Flag("AskJoobyThinkingDisableExplicitly"))
            };

            return options;
        }

        private bool OverTurnBudget(UsageDetails? usage, object? raw)
        {
            var limit = settings.Whole("AskJoobyAutomatedTurnTokenBudget");

            if (usage is null || limit <= 0)
            {
                return false;
            }

            var spent = new TokenBudget(limit,
                cachedInputWeight: settings.Real("AskJoobyCachedTokenBudgetWeight"));

            spent.Record(usage.InputTokenCount ?? 0, usage.OutputTokenCount ?? 0,
                PromptCacheUsage.CachedInputTokens(usage, raw) ?? 0);

            return spent.Spent > limit;
        }

        private static AskJoobyDirectPromptResult Result(LlmPromptStatus status, string text, string runId)
        {
            return new AskJoobyDirectPromptResult(status, text, int.Parse(runId, CultureInfo.InvariantCulture));
        }
    }
}