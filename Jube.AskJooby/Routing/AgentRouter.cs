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
using System.Text;
using System.Text.RegularExpressions;
using Jube.AskJooby.Prompts;
using Jube.AskJooby.Agents.Basic.Models;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing.Interfaces;
using Jube.AskJooby.Routing.Models;
using Jube.AskJooby.Workflows;
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Routing
{
    public static partial class AgentRouter
    {
        private const string DefaultAgentType = "general";
        private const int EmbeddingTimeoutSeconds = 5;
        private const int ReplyExcerptCharacters = 300;

        public static async Task<string> RouteAsync(string task, IChatClient chatClient,
            IEmbeddingGenerator<string, Embedding<float>>? embedder,
            IReadOnlyDictionary<string, AgentDefinition> availableAgents,
            string? recentContext = null, ChatOptions? chatOptions = null,
            IAgentRoutingLedger? ledger = null, IRoutingContinuityClient? continuity = null,
            ConversationRoutingContext? conversation = null, ExemplarEmbeddingCache? exemplarCache = null,
            string? pinnedAgentType = null, CancellationToken token = default)
        {
            var cache = exemplarCache ?? ExemplarEmbeddingCache.Shared;
            var stopwatch = Stopwatch.StartNew();
            var observed = new RoutingObservation();

            if (!string.IsNullOrWhiteSpace(pinnedAgentType)
                && availableAgents.TryGetValue(pinnedAgentType, out var pinned) && !pinned.IsInternal)
            {
                return await RecordAsync(AgentRoutingStage.Pinned, pinnedAgentType).ConfigureAwait(false);
            }

            var direct = RoutingDirectRules.All.FirstOrDefault(rule =>
                availableAgents.TryGetValue(rule.AgentType, out var definition) && !definition.IsInternal
                && rule.Pattern.IsMatch(task));

            if (direct is not null)
            {
                return await RecordAsync(AgentRoutingStage.Pattern, direct.AgentType).ConfigureAwait(false);
            }

            var candidates = RoutingRules.All.Where(rule => availableAgents.ContainsKey(rule.AgentType)
                                                            && !(conversation is
                                                                 {
                                                                     LastDeclined: true,
                                                                     LastAgentType: { } declinedAgent
                                                                 }
                                                                 && string.Equals(rule.AgentType, declinedAgent,
                                                                     StringComparison.Ordinal))).ToList();

            if (candidates.Count == 0)
            {
                return await RecordAsync(AgentRoutingStage.NoCandidates, DefaultAgentType).ConfigureAwait(false);
            }

            var regexMatch = candidates.FirstOrDefault(rule => rule.Patterns.Any(pattern => pattern.IsMatch(task)));

            if (regexMatch is not null)
            {
                return await RecordAsync(AgentRoutingStage.Pattern, regexMatch.AgentType).ConfigureAwait(false);
            }

            if (continuity is not null && conversation is not { LastDeclined: true }
                                       && await StickyAgentAsync(continuity, availableAgents, token)
                                               .ConfigureAwait(false)
                                           is { } sticky)
            {
                return await RecordAsync(AgentRoutingStage.Continuity, sticky).ConfigureAwait(false);
            }

            EmbeddingScores? scores = null;

            if (embedder is not null)
            {
                try
                {
                    scores = await ScoreByEmbeddingAsync(task, embedder, candidates, cache, token)
                        .ConfigureAwait(false);

                    observed.EmbeddingRequests = scores.Requests;
                    observed.EmbeddingValues = scores.Values;
                    observed.Score = scores.Best().Score;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    observed.Error = ex.Message;
                }
            }

            if (ConversationRouting.Decide(task, conversation, candidates, scores) is { } conversational)
            {
                observed.Score = ConversationRouting.ScoreOf(scores, conversational) ?? observed.Score;

                return await RecordAsync(AgentRoutingStage.Conversation, conversational).ConfigureAwait(false);
            }

            if (scores?.Best() is ({ } embeddingMatch, >= RoutingRules.EmbeddingConfidenceThreshold)
                && !RoutingSafeguard.IsAmbiguous(scores))
            {
                return await RecordAsync(AgentRoutingStage.Embedding, embeddingMatch).ConfigureAwait(false);
            }

            var llmMatch = await RouteByLlmAsync(task, chatClient, candidates, recentContext, chatOptions,
                    conversation, token)
                .ConfigureAwait(false);

            if (llmMatch is null || !availableAgents.ContainsKey(llmMatch))
            {
                return await RecordAsync(AgentRoutingStage.Default, DefaultAgentType).ConfigureAwait(false);
            }

            if (RoutingSafeguard.ReviewModelPick(llmMatch, scores) is { } corrected
                && availableAgents.ContainsKey(corrected))
            {
                return await RecordAsync(AgentRoutingStage.Safeguard, corrected).ConfigureAwait(false);
            }

            return await RecordAsync(AgentRoutingStage.Model, llmMatch).ConfigureAwait(false);

            async Task<string> RecordAsync(AgentRoutingStage stage, string agentType)
            {
                stopwatch.Stop();

                if (ledger is not null)
                {
                    await ledger.RecordAsync(new AgentRoutingDecision(stage, agentType, observed.Score,
                        observed.EmbeddingRequests, observed.EmbeddingValues, stopwatch.ElapsedMilliseconds,
                        observed.Error), token).ConfigureAwait(false);
                }

                return agentType;
            }
        }

        public static async Task<int> WarmExemplarCacheAsync(IEmbeddingGenerator<string, Embedding<float>> embedder,
            ExemplarEmbeddingCache? exemplarCache = null, CancellationToken token = default)
        {
            var exemplarEmbeddingsCache = (exemplarCache ?? ExemplarEmbeddingCache.Shared).Vectors;

            var uncached = RoutingRules.All
                .SelectMany(rule => rule.Exemplars)
                .Where(exemplar => !exemplarEmbeddingsCache.ContainsKey(exemplar))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (uncached.Count == 0)
            {
                return 0;
            }

            var generated = await embedder.GenerateAsync(uncached, cancellationToken: token)
                .ConfigureAwait(false);

            if (generated.Count != uncached.Count)
            {
                return 0;
            }

            for (var index = 0; index < uncached.Count; index++)
            {
                exemplarEmbeddingsCache.TryAdd(uncached[index], generated[index].Vector.ToArray());
            }

            return uncached.Count;
        }

        private static async Task<string?> StickyAgentAsync(IRoutingContinuityClient continuity,
            IReadOnlyDictionary<string, AgentDefinition> availableAgents, CancellationToken token)
        {
            try
            {
                var position = await continuity.ReadAsync(token).ConfigureAwait(false);

                if (position?.LastAgentType is not { } agentType
                    || !availableAgents.ContainsKey(agentType)
                    || WorkflowPosition.Find(position.WorkflowId) is not { } workflow)
                {
                    return null;
                }

                return WorkflowPosition.Outstanding(workflow, position.Progress).Count > 0
                    ? agentType
                    : null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return null;
            }
        }

        private static async Task<EmbeddingScores> ScoreByEmbeddingAsync(
            string task, IEmbeddingGenerator<string, Embedding<float>> embedder,
            IReadOnlyList<RoutingRule> candidates, ExemplarEmbeddingCache cache, CancellationToken token)
        {
            var exemplarEmbeddingsCache = cache.Vectors;

            var uncached = candidates
                .SelectMany(rule => rule.Exemplars)
                .Where(exemplar => !exemplarEmbeddingsCache.ContainsKey(exemplar))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var batch = new List<string>(uncached.Count + 1) { task };
            batch.AddRange(uncached);

            using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(EmbeddingTimeoutSeconds));
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, guard.Token);

            try
            {
                var generated = await embedder.GenerateAsync(batch, cancellationToken: linked.Token)
                    .ConfigureAwait(false);

                if (generated.Count != batch.Count)
                {
                    return new EmbeddingScores(new Dictionary<string, double>(), 1, batch.Count);
                }

                var taskEmbedding = generated[0].Vector.ToArray();

                for (var index = 0; index < uncached.Count; index++)
                {
                    exemplarEmbeddingsCache.TryAdd(uncached[index], generated[index + 1].Vector.ToArray());
                }

                var byAgent = new Dictionary<string, double>(StringComparer.Ordinal);

                foreach (var rule in candidates)
                {
                    foreach (var exemplar in rule.Exemplars)
                    {
                        if (!exemplarEmbeddingsCache.TryGetValue(exemplar, out var exemplarEmbedding))
                        {
                            continue;
                        }

                        var score = CosineSimilarity(taskEmbedding, exemplarEmbedding);

                        if (!byAgent.TryGetValue(rule.AgentType, out var current) || score > current)
                        {
                            byAgent[rule.AgentType] = score;
                        }
                    }
                }

                return new EmbeddingScores(byAgent, 1, batch.Count);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return new EmbeddingScores(new Dictionary<string, double>(), 1, batch.Count);
            }
        }

        private static async Task<string?> RouteByLlmAsync(
            string task, IChatClient chatClient, IReadOnlyList<RoutingRule> candidates, string? recentContext,
            ChatOptions? chatOptions, ConversationRoutingContext? conversation, CancellationToken token)
        {
            var options = string.Join(
                "\n", candidates.Select(rule => $"- {rule.AgentType}: {rule.Description}"));

            var preceding = string.IsNullOrWhiteSpace(recentContext)
                ? string.Empty
                : $"\n\nEarlier in this conversation the caller asked:\n{recentContext}\n\nUse that only to " +
                  "understand what the task below refers to. Route the task itself, not the earlier questions.";

            var previous = DescribePreviousTurn(conversation);

            var prompt = UtilityPrompts.Router(options, preceding, previous, task);

            var response = await chatClient
                .GetResponseAsync([new ChatMessage(ChatRole.User, prompt)], chatOptions, token)
                .ConfigureAwait(false);

            var reply = response.Text.Trim().Trim('.', '"').ToLowerInvariant();

            if (string.IsNullOrEmpty(reply))
            {
                return null;
            }

            return candidates.FirstOrDefault(rule => rule.AgentType.Equals(reply, StringComparison.OrdinalIgnoreCase))
                ?.AgentType;
        }

        private static string DescribePreviousTurn(ConversationRoutingContext? conversation)
        {
            if (conversation is null || string.IsNullOrWhiteSpace(conversation.LastAgentType))
            {
                return string.Empty;
            }

            var builder = new StringBuilder();

            builder.Append("\n\nThe previous turn of this conversation was handled by ")
                .Append(conversation.LastAgentType).Append('.');

            if (!string.IsNullOrWhiteSpace(conversation.LastReply))
            {
                var excerpt = Whitespace().Replace(conversation.LastReply.Trim(), " ");

                if (excerpt.Length > ReplyExcerptCharacters)
                {
                    excerpt = excerpt[..ReplyExcerptCharacters];
                }

                builder.Append(" Its reply began: \"").Append(excerpt).Append("\".");
            }

            builder.Append(" If the task below follows on from that reply, such as agreeing, correcting it or " +
                           "asking for more, choose the same specialist unless the subject has clearly changed.");

            return builder.ToString();
        }

        private static double CosineSimilarity(float[] left, float[] right)
        {
            if (left.Length != right.Length)
            {
                return 0;
            }

            double dot = 0;
            double leftMagnitude = 0;
            double rightMagnitude = 0;

            for (var i = 0; i < left.Length; i++)
            {
                dot += left[i] * right[i];
                leftMagnitude += left[i] * left[i];
                rightMagnitude += right[i] * right[i];
            }

            if (leftMagnitude == 0 || rightMagnitude == 0)
            {
                return 0;
            }

            return dot / (Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude));
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();

        private sealed class RoutingObservation
        {
            public int EmbeddingRequests { get; set; }
            public int EmbeddingValues { get; set; }
            public double? Score { get; set; }
            public string? Error { get; set; }
        }
    }
}