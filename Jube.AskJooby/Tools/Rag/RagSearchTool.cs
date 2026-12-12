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

using System.ComponentModel;
using System.Text;
using System.Globalization;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Rag;
using Jube.AskJooby.Rag.Models;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Interfaces;
using Jube.AskJooby.Security.Models;
using Jube.AskJooby.Tools.Rag.Interfaces;

namespace Jube.AskJooby.Tools.Rag
{
    public sealed class RagSearchTool(
        IRagClient rag,
        int topK = RagDefaults.TopK,
        double minScore = 0,
        IRetrievedBiteLedger? ledger = null,
        IRunRecorder? recorder = null,
        string? runId = null,
        double? relevanceFloor = null,
        IAgentGuardRejectionLedger? guardRejectionLedger = null,
        IReadOnlyList<AgentGuardRuleSetting>? agentGuardRules = null,
        string? routingDomain = null)
    {
        private const string ResultGuardPipelineName = "askjooby-rag-withheld";
        private const int MaxAllowedBites = 8;
        private const int MaxAllowedCandidates = 50;

        [Description(
            "Searches the Pasture -- Jube documentation, rule taxonomy, code, and database " +
            "schema, chunked into Bites -- and returns the most relevant Bites. Use this before " +
            "writing anything that depends on Jube-specific knowledge -- a token/extension name, " +
            "a rule structure, a table name -- rather than relying on what you already believe " +
            "about Jube. " +
            "Two searches run underneath, a keyword one and a meaning-based one, and their " +
            "rankings are merged by reciprocal rank fusion before you see anything; when you work within " +
            "a domain, a third meaning-based search over that domain's Bites joins the merge, so Bites of " +
            "your own domain rank a little higher without anything else being left out. That is worth " +
            "knowing when you read the order: a Bite near the top is one several searches liked, " +
            "which is a stronger signal than a high score from any one alone, and a Bite further " +
            "down may still be the one that answers you -- it may simply have been found by only " +
            "one of them. Read what came back and judge it, rather than taking the first Bite " +
            "as the answer. " +
            "A reranker is also in place, and it changes how wide you should search. After the two " +
            "searches are merged, it reads your query against every candidate together and keeps the " +
            "best of them, so cast the net wide: set candidates (up to 50) for how many Bites the " +
            "search may consider, then set maxBites for how many you actually receive back (up to 8). " +
            "Only the Bites you receive enter your context, so a wide candidate pool costs you nothing " +
            "beyond the reranking itself. Do not hold back on candidates to save tokens; hold back on " +
            "maxBites. " +
            "A Bite already given to you earlier in this turn is named rather than " +
            "printed again; it has not changed, so scroll up for it instead of searching again.")]
#pragma warning disable VSTHRD200
        public async Task<string> SearchRag(
#pragma warning restore VSTHRD200
            [Description("The search query -- a natural-language description of what you need to know.")]
            string query,
            [Description(
                "How many Bites to return to you, after reranking. Leave unset to use the deployment " +
                "default. Use a lower number (1-2) for a narrow, specific lookup where extra Bites would " +
                "just be noise; use a higher number (up to 8) for a broad question, or when you're not " +
                "confident which Bite will actually answer it.")]
            int? maxBites = null,
            [Description(
                "How many candidate Bites the search may consider before the reranker chooses from them. " +
                "Set this wide (20-50) for any question the reranker should judge: it reads each " +
                "candidate against your query, and a wider pool gives it more to choose the best from. " +
                "Leave unset to use the deployment default.")]
            int? candidates = null,
            CancellationToken token = default)
        {
            if (ledger is not null && !ledger.TryStartSearch())
            {
                return "You have used this turn's allowance of Pasture searches. Answer from the Bites you "
                       + "already have, saying plainly what you could not confirm, or ask the caller a "
                       + "clarifying question -- do not keep searching.";
            }

            var result = await SearchAllowedAsync(query, maxBites, candidates, token);
            var notice = await CorpusNoticeAsync(token);

            return string.IsNullOrWhiteSpace(notice)
                ? result
                : result + Environment.NewLine + Environment.NewLine + notice;
        }

        private async Task<string?> CorpusNoticeAsync(CancellationToken token)
        {
            try
            {
                return await rag.CorpusNoticeAsync(token);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                return null;
            }
        }

        private async Task<string> SearchAllowedAsync(string query, int? maxBites, int? candidates,
            CancellationToken token)
        {
            var effectiveTopK = maxBites.HasValue ? Math.Clamp(maxBites.Value, 1, MaxAllowedBites) : topK;
            var width = candidates.HasValue ? Math.Clamp(candidates.Value, 1, MaxAllowedCandidates) : 0;
            var found = await rag.SearchAsync(query, effectiveTopK, minScore, width, recorder, runId, routingDomain,
                token);

            if (found.Count == 0)
            {
                return "No matching Bites found.";
            }

            var screened = await AskJoobyHitScreen.ScreenAsync(found, hit => $"{hit.QualifiedName}\n{hit.Content}",
                ResultGuardPipelineName, "Bite", "Bites", guardRejectionLedger, agentGuardRules, token);

            var withheldNote = AskJoobyHitScreen.WithheldNote(screened.Withheld, "Bite", "Bites");
            var hits = screened.Clean;

            if (hits.Count == 0)
            {
                return withheldNote + " Nothing else matched, so there is nothing from the Pasture to use for this "
                                    + "question. Say plainly that the Pasture could not confirm it.";
            }

            var belowFloor = relevanceFloor is { } floor
                ? hits.Where(hit => hit.Reranked && hit.Score < floor).ToList()
                : [];

            if (belowFloor.Count == hits.Count)
            {
                return "No sufficiently relevant Bites. The reranker's best relevance score was "
                       + Score(belowFloor.Max(hit => hit.Score))
                       + $", below the floor of {Score(relevanceFloor!.Value)}, so nothing was returned rather "
                       + "than Bites that probably do not answer this. The Pasture may not cover this question. "
                       + "Either ask a materially different question, or answer from what you already hold and "
                       + "say plainly that the Pasture did not confirm it.";
            }

            if (belowFloor.Count > 0)
            {
                hits = [.. hits.Except(belowFloor)];
            }

            var fresh = new List<RagChunk>();
            var repeated = new List<string>();

            foreach (var hit in hits)
            {
                var key = $"{hit.Category}/{hit.Kind}/{hit.QualifiedName}/{hit.SourceFile}";

                if (ledger is null || ledger.Register(key))
                {
                    fresh.Add(hit);
                }
                else
                {
                    repeated.Add(hit.QualifiedName ?? hit.SourceFile ?? hit.Hash);
                }
            }

            var builder = new StringBuilder();

            builder.AppendLine($"Found {hits.Count} Bite{(hits.Count == 1 ? "" : "s")}"
                               + (repeated.Count > 0
                                   ? $", {fresh.Count} of them new."
                                   : ".")
                               + (belowFloor.Count > 0
                                   ? $" {belowFloor.Count} lower scoring Bite{(belowFloor.Count == 1 ? " was" : "s were")} "
                                     + "left out as not relevant enough."
                                   : string.Empty)
                               + (withheldNote.Length > 0 ? " " + withheldNote : string.Empty));

            if (repeated.Count > 0)
            {
                builder.AppendLine();

                builder.AppendLine("Already given to you earlier this turn, unchanged, scroll up rather than "
                                   + "searching for them again: " + string.Join("; ", repeated));
            }

            if (fresh.Count == 0)
            {
                builder.AppendLine();

                builder.AppendLine("Nothing new -- every Bite that came back is one you already have. "
                                   + "Rewording this question will keep returning these same Bites, so "
                                   + "stop asking it. Either ask a materially DIFFERENT question (a "
                                   + "different mechanism, table, token or field by name), or use a "
                                   + "different tool: delegate it to the specialist Joobrik whose slice "
                                   + "owns it, query the data directly, or read the configuration off the "
                                   + "live platform. You have plenty of tools and this is not one of them "
                                   + "any more. If none of that will answer it, say plainly what the "
                                   + "Pasture does not cover rather than searching again.");

                return builder.ToString();
            }

            builder.AppendLine();
            builder.AppendLine("Relevant Bites, most relevant first. Where the reranker scored a Bite its relevance "
                               + "score is shown under its heading: higher is more relevant, and a low score means "
                               + "the Bite may not answer the question.");
            builder.AppendLine();

            foreach (var hit in fresh)
            {
                builder.AppendLine($"[{hit.Category}/{hit.Kind}] {hit.QualifiedName} ({hit.SourceFile})");

                if (hit.Reranked)
                {
                    builder.AppendLine($"Relevance score: {Score(hit.Score)}");
                }

                builder.AppendLine(hit.Content);
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private static string Score(double score)
        {
            return score.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}