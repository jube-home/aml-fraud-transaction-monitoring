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

using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;

namespace Jube.Service.AskJoobyConversation
{
    internal static class AskJoobyTranscriptEntries
    {
        public static List<int> RootRunIds(IEnumerable<AskJoobyMessage> entries)
        {
            return [.. entries.Where(w => w.AskJoobyRunId.HasValue).Select(w => w.AskJoobyRunId!.Value).Distinct()];
        }

        public static Dictionary<int, List<AskJoobyMessageAttachmentDto>> AttachmentsByMessageId(
            IEnumerable<AskJoobyFile> files)
        {
            return files.Where(f => f.AskJoobyMessageId.HasValue)
                .GroupBy(f => f.AskJoobyMessageId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(f => new AskJoobyMessageAttachmentDto
                {
                    Id = f.Id, Name = f.Name ?? "file", Kind = AttachmentKind(f)
                }).ToList());
        }

        public static string AttachmentKind(AskJoobyFile file)
        {
            if (file.KindId == (short)AskJoobyFileKind.Export)
            {
                return nameof(AskJoobyFileKind.Export);
            }

            var kind = AskJoobyAttachmentTypePolicy.ForExtension(file.Name)?.Kind ?? AskJoobyContentKind.Text;

            return kind.ToString();
        }

        public static async Task<Dictionary<int, RunStats>> BuildRunStatsAsync(DbContext dbContext,
            int conversationId, IReadOnlyCollection<int> rootRunIds, bool showCost, bool showCachedTokens,
            CancellationToken token)
        {
            if (rootRunIds.Count == 0)
            {
                return new Dictionary<int, RunStats>();
            }

            var modelCallRepository = new AskJoobyModelCallRepository(dbContext);
            var embeddingCallRepository = new AskJoobyEmbeddingCallRepository(dbContext);
            var rerankCallRepository = new AskJoobyRerankCallRepository(dbContext);

            var allRuns = await new AskJoobyRunRepository(dbContext)
                .ListByConversationAsync(conversationId, token).ConfigureAwait(false);
            var runById = allRuns.ToDictionary(r => r.Id);

            var childrenByParent = allRuns.Where(w => w.ParentAskJoobyRunId.HasValue)
                .GroupBy(g => g.ParentAskJoobyRunId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(s => s.Id).ToList());

            var endpointFeesByKind = showCost
                ? (await new AskJoobyEndpointFeeRepository(dbContext).ListAsync(token).ConfigureAwait(false))
                .GroupBy(fee => fee.EndpointKindId)
                .ToDictionary(g => g.Key, IReadOnlyList<AskJoobyEndpointFee> (g) => [.. g])
                : null;

            var rerankFeesByModelType = showCost
                ? (await new AskJoobyRerankFeeRepository(dbContext).ListAsync(token).ConfigureAwait(false))
                .ToDictionary(fee => fee.ModelTypeId)
                : null;

            var result = new Dictionary<int, RunStats>();

            foreach (var rootId in rootRunIds)
            {
                var treeIds = AskJoobyConversationService.CollectRunTree(rootId, childrenByParent);

                var (inputTokens, outputTokens, cachedInputTokens) = await modelCallRepository
                    .GetTotalsByRunIdsAsync(treeIds, token).ConfigureAwait(false);

                var durationMs = runById.TryGetValue(rootId, out var rootRun) ? rootRun.DurationMs : null;

                int? joobrikCount = null;
                int? distinctJoobrikCount = null;
                int? embeddingInputTokens = null;
                int? rerankDocumentsCompared = null;
                double? chatCost = null;
                double? embeddingCost = null;
                double? rerankCost = null;
                double? totalCost = null;

                if (showCost)
                {
                    joobrikCount = treeIds.Count;

                    distinctJoobrikCount = treeIds
                        .Select(id => runById.TryGetValue(id, out var run) ? run.AgentType : null)
                        .Where(agentType => agentType is not null)
                        .Distinct(StringComparer.Ordinal)
                        .Count();

                    var modelCalls = await modelCallRepository.ListByRunIdsAsync(treeIds, token)
                        .ConfigureAwait(false);
                    var embeddingCalls = await embeddingCallRepository.ListByRunIdsAsync(treeIds, token)
                        .ConfigureAwait(false);
                    var rerankCalls = await rerankCallRepository.ListByRunIdsAsync(treeIds, token)
                        .ConfigureAwait(false);

                    embeddingInputTokens = embeddingCalls.Sum(call => call.InputTokens ?? 0);
                    rerankDocumentsCompared = rerankCalls.Sum(call => call.DocumentsCompared ?? 0);

                    var anyRateMissing = false;

                    if (modelCalls.Count > 0)
                    {
                        chatCost = AskJoobyConversationService.PriceModelCalls(modelCalls, endpointFeesByKind!);
                        anyRateMissing |= chatCost is null;
                    }

                    if (embeddingCalls.Count > 0)
                    {
                        embeddingCost = AskJoobyConversationService.PriceEmbeddingCalls(embeddingCalls,
                            endpointFeesByKind!);
                        anyRateMissing |= embeddingCost is null;
                    }

                    if (rerankCalls.Count > 0)
                    {
                        rerankCost = AskJoobyConversationService.PriceRerankCalls(rerankCalls,
                            rerankFeesByModelType!);
                        anyRateMissing |= rerankCost is null;
                    }

                    totalCost = anyRateMissing
                        ? null
                        : (chatCost ?? 0) + (embeddingCost ?? 0) + (rerankCost ?? 0);
                }

                result[rootId] = new RunStats(inputTokens, outputTokens, durationMs,
                    showCachedTokens ? cachedInputTokens : null, joobrikCount, distinctJoobrikCount,
                    embeddingInputTokens, rerankDocumentsCompared, chatCost, embeddingCost, rerankCost, totalCost);
            }

            return result;
        }
    }
}