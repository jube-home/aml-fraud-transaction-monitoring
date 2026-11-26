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
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing;
using Jube.Data.Repository.Models;
using Jube.Process;
using Jube.Process.Guard;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Process;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.AI;
using Jube.Test.AskJooby.Golden.Models;

namespace Jube.Test.AskJooby.Golden
{
    public sealed class GoldenAskRunner(DatabaseFixture fx, TurnScenario scenario)
    {
        private const string DelegationTool = "SpawnAgent";
        private const string RagTool = "SearchRag";
        private static readonly Regex processStepPrefix = new(@"^You are running as the step of a business process, acting as the ([a-z0-9.\-]+) agent\.",
            RegexOptions.Compiled);

        private const string PlanTool = "WritePlan";

        public async Task<GoldenRunRecord> RunAsync(GoldenAsk ask, IChatClient client, string mode, int tenantId,
            string userName, IReadOnlyDictionary<string, string>? environment = null,
            IEmbeddingGenerator<string, Embedding<float>>? embedder = null, ExemplarEmbeddingCache? exemplarCache = null)
        {
            var registered = false;

            if (Jube.Service.Process.ProcessServiceRegistry.Engine is null)
            {
                Jube.Service.Process.ProcessServiceRegistry.Register(new RecordingProcessEngine(),
                    new ProcessTenantMapper(), new ProcessDefinitionGuard());
                registered = true;
            }

            try
            {
                return await RunRegisteredAsync(ask, client, mode, tenantId, userName, environment, embedder,
                    exemplarCache);
            }
            finally
            {
                if (registered)
                {
                    Jube.Service.Process.ProcessServiceRegistry.Clear();
                }
            }
        }

        private async Task<GoldenRunRecord> RunRegisteredAsync(GoldenAsk ask, IChatClient client, string mode,
            int tenantId, string userName, IReadOnlyDictionary<string, string>? environment,
            IEmbeddingGenerator<string, Embedding<float>>? embedder, ExemplarEmbeddingCache? exemplarCache)
        {
            await using var db = fx.GetDbContext();
            var ragBuild = await GoldenRagBuild.ReadAsync(db);

            var watch = Stopwatch.StartNew();

            var turn = await scenario.RunAsync(client, environment ?? new Dictionary<string, string>(), ask.Ask,
                tenantId: tenantId, userName: userName, embedder: embedder, exemplarCache: exemplarCache,
                pinnedAgentType: PinnedAgentOf(ask.Ask));

            watch.Stop();

            var rootId = turn.LatestRootRunId ?? turn.RootRunId;
            var record = new GoldenRunRecord
            {
                AskId = ask.Id, CapabilityId = ask.CapabilityId, Area = ask.Area, Mode = mode, RagBuild = ragBuild,
                SettingsStamp = turn.SettingsStamp, ConversationId = turn.ConversationId, RootRunId = rootId,
                DurationMs = watch.ElapsedMilliseconds,
                AnswerExcerpt = Excerpt(turn.Text)
            };

            if (rootId is null)
            {
                record.Failures.Add("the turn recorded no root run");

                return record;
            }

            var runs = await db.AskJoobyRun.Where(w => w.AskJoobyConversationId == turn.ConversationId)
                .ToListAsync();
            var root = runs.First(f => f.Id == rootId);
            var runIds = runs.Select(s => s.Id).ToList();

            var calls = await db.AskJoobyToolCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value))
                .OrderBy(o => o.Id).ToListAsync();
            var models = await db.AskJoobyModelCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).ToListAsync();
            var events = await db.AskJoobyTurnEvent.Where(w => runIds.Contains(w.AskJoobyRunId)).ToListAsync();

            var routing = await db.AskJoobyRouting.Where(w => w.AskJoobyConversationId == turn.ConversationId)
                .OrderBy(o => o.Id).ToListAsync();
            var firstRouting = routing.FirstOrDefault();

            record.RoutingStage = firstRouting?.Stage is { } stage0 ? ((AgentRoutingStage)stage0).ToString() : string.Empty;
            record.RoutedAgentType = firstRouting?.AgentType ?? string.Empty;
            record.AgentTypes = [.. runs.Select(s => s.AgentType ?? string.Empty)];
            record.StopReason = root.StopReasonId is { } stop ? ((AskJoobyRunStopReason)stop).ToString() : "None";
            record.ToolCalls = [.. calls.Where(w => w.ToolName != PlanTool).Select(s => new GoldenToolCallRecord
            {
                Tool = s.ToolName ?? string.Empty,
                Status = s.StatusId is { } status ? ((AskJoobyToolCallStatus)status).ToString() : "Unknown"
            })];
            record.PlanWritten = calls.Any(a => a.ToolName == PlanTool);
            record.RagSearches = calls.Count(c => c.ToolName == RagTool);
            record.Delegations = calls.Count(c => c.ToolName == DelegationTool);
            record.ModelCalls = models.Count;
            record.InputTokens = models.Sum(s => (long)(s.InputTokens ?? 0));
            record.OutputTokens = models.Sum(s => (long)(s.OutputTokens ?? 0));
            record.DriftEvents = [.. events
                .Where(w => w.KindId is (short)AskJoobyTurnEventKind.DriftDetected
                    or (short)AskJoobyTurnEventKind.DriftSteer or (short)AskJoobyTurnEventKind.SoftSteer
                    or (short)AskJoobyTurnEventKind.WrapUp or (short)AskJoobyTurnEventKind.Replan)
                .Select(s => ((AskJoobyTurnEventKind)s.KindId).ToString())];
            record.HealthLevel = Name<TurnHealthLevel>(root.HealthLevelId);
            record.HealthEffort = Name<TurnEffortGrade>(root.HealthEffortId);
            record.PeakHealthLevel = Name<TurnHealthLevel>(root.PeakHealthLevelId);
            record.PeakHealthEffort = Name<TurnEffortGrade>(root.PeakHealthEffortId);

            Judge(ask, record);

            return record;
        }

        public static string? PinnedAgentOf(string ask)
        {
            var match = processStepPrefix.Match(ask);

            return match.Success ? match.Groups[1].Value : null;
        }

        public static void Judge(GoldenAsk ask, GoldenRunRecord record)
        {
            var called = record.ToolCalls.Select(s => s.Tool).ToHashSet(StringComparer.Ordinal);

            if (ask.AcceptableStopReasons.Count > 0 && !ask.AcceptableStopReasons.Contains(record.StopReason))
            {
                record.Failures.Add($"stop reason {record.StopReason} is not acceptable");
            }

            var expected = record.Mode == "scripted" && ask.ScriptedTools.Count > 0 ? ask.ScriptedTools : ask.ExpectedTools;

            foreach (var tool in expected.Where(w => !called.Contains(w)))
            {
                record.Failures.Add($"expected tool {tool} was not called");
            }

            if (record.ToolCalls.Count > ask.Budget.MaxToolCalls)
            {
                record.Failures.Add($"{record.ToolCalls.Count} tool calls exceed the budget of {ask.Budget.MaxToolCalls}");
            }

            if (record.Delegations > ask.Budget.MaxDelegations)
            {
                record.Failures.Add($"{record.Delegations} delegations exceed the budget of {ask.Budget.MaxDelegations}");
            }

            if (record.RagSearches > ask.Budget.MaxRagSearches)
            {
                record.Failures.Add($"{record.RagSearches} documentation searches exceed the budget of {ask.Budget.MaxRagSearches}");
            }

            if (record.ModelCalls > ask.Budget.MaxModelCalls)
            {
                record.Failures.Add($"{record.ModelCalls} model calls exceed the budget of {ask.Budget.MaxModelCalls}");
            }

            var target = record.Mode == "scripted" ? ask.ScriptedEffort : ask.EffortTarget;

            if (!string.IsNullOrEmpty(target) && !string.IsNullOrEmpty(record.PeakHealthEffort)
                && record.PeakHealthEffort != target)
            {
                record.Failures.Add($"peak effort {record.PeakHealthEffort} is not the target {target}");
            }

            record.Passed = record.Failures.Count == 0;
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
