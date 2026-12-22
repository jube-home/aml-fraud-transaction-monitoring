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

using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Jube.AskJooby.Guidance;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability.Models;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyGoldenRunFactsQuery;
using Jube.Data.Query.GetRagBuildStampQuery;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public sealed partial class GoldenAskRunner(DbContext dbContext)
    {
        private const string DelegationTool = "SpawnAgent";
        private const string RagTool = "SearchRag";
        private const string PlanTool = "WritePlan";

        [GeneratedRegex(@"^You are running as the step of a business process, acting as the ([a-z0-9.\-]+) agent\.")]
        private static partial Regex ProcessStepPrefix();

        public async Task<GoldenRunRecord> RunAsync(GoldenAsk ask, GoldenRunOptions options,
            CancellationToken token = default)
        {
            var ragBuild = (await new GetRagBuildStampQuery(dbContext).ExecuteAsync(token).ConfigureAwait(false)).Stamp;

            var service = await AskJoobyConversationService.CreateAsync(dbContext, options.UserName, options.Log,
                options.Localizers, options.ChangeBus, options.ChatClient, options.Embedder,
                validationChatClient: options.ValidationChatClient, connectionString: options.ConnectionString,
                dynamicEnvironment: options.DynamicEnvironment, ragReranker: options.Reranker,
                guidanceExchange: new AgentGuidanceExchange(), settings: options.Settings,
                token: token).ConfigureAwait(false);

            service.ExemplarCache = options.ExemplarCache;

            var conversationId = options.ExistingConversationId
                                 ?? (await service.CreateAutomatedConversationAsync(options.Origin, token)
                                     .ConfigureAwait(false)).Id;

            var watch = Stopwatch.StartNew();
            var streamed = new StringBuilder();
            var notices = new List<string>();

            await foreach (var item in service.SendMessageAsync(conversationId, ask.Ask, null, null, null,
                               PinnedAgentOf(ask.Ask), token: token).ConfigureAwait(false))
            {
                if (item.Kind == "Text" && !string.IsNullOrEmpty(item.Text))
                {
                    streamed.AppendLine(item.Text);
                }
                else if (item.Kind is not ("Text" or "Step" or "Title") && !string.IsNullOrEmpty(item.Text)
                                                                        && notices.Count < 3)
                {
                    notices.Add($"{item.Kind}: {item.Text}");
                }
            }

            watch.Stop();

            var replayed = await service.GetMessagesAsync(conversationId, token).ConfigureAwait(false);
            var saved = string.Join("\n", replayed.Where(w => w.Kind == "Text" && !string.IsNullOrEmpty(w.Text))
                .Select(s => s.Text));
            var text = string.Join("\n", streamed.ToString().TrimEnd('\r', '\n')) + "\n" + saved;

            var facts = await new GetAskJoobyGoldenRunFactsQuery(dbContext).ExecuteAsync(conversationId, token)
                .ConfigureAwait(false);

            var root = facts.Runs.Where(w => w.ParentAskJoobyRunId is null).MaxBy(o => o.Id);

            var record = new GoldenRunRecord
            {
                AskId = ask.Id, CapabilityId = ask.CapabilityId, Area = ask.Area, Mode = options.Mode,
                RagBuild = ragBuild, SettingsStamp = facts.Runs.FirstOrDefault(f => f.ParentAskJoobyRunId is null)
                    ?.SettingsStamp,
                ConversationId = conversationId, RootRunId = root?.Id, DurationMs = watch.ElapsedMilliseconds,
                AnswerExcerpt = Excerpt(text)
            };

            if (root is null)
            {
                record.Failures.Add(notices.Count == 0
                    ? "the turn recorded no root run"
                    : $"the turn recorded no root run ({string.Join("; ", notices)})");
                record.FailureKinds.Add(GoldenFailure.NoRootRun);

                if (notices.Count > 0 && string.IsNullOrWhiteSpace(record.AnswerExcerpt))
                {
                    record.AnswerExcerpt = Excerpt(string.Join("; ", notices));
                }

                return record;
            }

            var firstRouting = facts.FirstRouting;
            var calls = facts.ToolCalls;

            record.RoutingStage = firstRouting?.Stage is { } stage0
                ? ((AgentRoutingStage)stage0).ToString()
                : string.Empty;
            record.RoutedAgentType = firstRouting?.AgentType ?? string.Empty;
            record.AgentTypes = [.. facts.Runs.Select(s => s.AgentType ?? string.Empty)];
            record.StopReason = root.StopReasonId is { } stop ? ((AskJoobyRunStopReason)stop).ToString() : "None";
            record.ToolCalls =
            [
                .. calls.Where(w => w.ToolName != PlanTool).Select(s => new GoldenToolCallRecord
                {
                    Tool = s.ToolName ?? string.Empty,
                    Status = s.StatusId is { } status ? ((AskJoobyToolCallStatus)status).ToString() : "Unknown"
                })
            ];
            record.PlanWritten = calls.Any(a => a.ToolName == PlanTool);
            record.RagSearches = calls.Count(c => c.ToolName == RagTool);
            record.Delegations = calls.Count(c => c.ToolName == DelegationTool);
            record.ModelCalls = facts.ModelCalls;
            record.InputTokens = facts.InputTokens;
            record.OutputTokens = facts.OutputTokens;
            record.DriftEvents =
            [
                .. facts.TurnEventKindIds
                    .Where(w => w is (short)AskJoobyTurnEventKind.DriftDetected
                        or (short)AskJoobyTurnEventKind.DriftSteer or (short)AskJoobyTurnEventKind.SoftSteer
                        or (short)AskJoobyTurnEventKind.WrapUp or (short)AskJoobyTurnEventKind.Replan)
                    .Select(s => ((AskJoobyTurnEventKind)s).ToString())
            ];
            record.HealthLevel = Name<TurnHealthLevel>(root.HealthLevelId);
            record.HealthEffort = Name<TurnEffortGrade>(root.HealthEffortId);
            record.PeakHealthLevel = Name<TurnHealthLevel>(root.PeakHealthLevelId);
            record.PeakHealthEffort = Name<TurnEffortGrade>(root.PeakHealthEffortId);

            GoldenAskJudge.Judge(ask, record);

            return record;
        }

        public static string? PinnedAgentOf(string ask)
        {
            var match = ProcessStepPrefix().Match(ask);

            return match.Success ? match.Groups[1].Value : null;
        }

        private static string Name<T>(byte? id) where T : struct, Enum
        {
            return id is { } value ? ((T)Enum.ToObject(typeof(T), (int)value)).ToString() : string.Empty;
        }

        private static string Excerpt(string text)
        {
            var flat = string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

            return flat.Length > 600 ? flat[..600] + "..." : flat;
        }
    }
}