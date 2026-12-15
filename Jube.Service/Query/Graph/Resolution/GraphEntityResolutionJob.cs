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

using System.Text.Json;
using Jube.Data.Query.InsertGraphEntityMatchHardIdentifierQuery;
using Jube.Data.Query.UpdateGraphEntityMatchAutoConfirmedQuery;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dictionary.Fuzzy;
using Jube.Dto.Options;
using Jube.Engine.Sanctions;
using Jube.Service.Query.Graph.Resolution.Models;
using log4net;
using Jube.Data.Query.RecomputeGraphEntityResolutionQuery;

namespace Jube.Service.Query.Graph.Resolution
{
    public sealed class GraphEntityResolutionJob(
        ConnectionStringSource connectionString,
        ILog log,
        GraphEntityResolutionOptions options)
    {
        public const double HardPosterior = 0.999;
        public const double ExactAgreementM = 0.95;
        public const double CloseAgreementM = 0.6;
        public const double CloseAgreementU = 0.001;

        public async Task<GraphEntityResolutionResult> RunOnceAsync(CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString,
                log);

            var tenants = await new GraphRegistryRepository(dbContext, 0)
                .ListTenantRegistryIdAllTenantsActiveOnlyAsync(token).ConfigureAwait(false);

            int hard = 0, fuzzy = 0, auto = 0, resolved = 0;

            foreach (var tenant in tenants.OrderBy(t => t))
            {
                token.ThrowIfCancellationRequested();

                hard += await new InsertGraphEntityMatchHardIdentifierQuery(dbContext)
                    .ExecuteAsync(tenant, HardPosterior, options.MaximumCluster, token).ConfigureAwait(false);

                fuzzy += await FuzzyAsync(dbContext, tenant, token).ConfigureAwait(false);

                if (options.AutoConfirmHard)
                {
                    auto += await new UpdateGraphEntityMatchAutoConfirmedQuery(dbContext).ExecuteAsync(tenant, token)
                        .ConfigureAwait(false);
                }

                resolved += await new RecomputeGraphEntityResolutionQuery(dbContext, tenant)
                    .ExecuteAsync(token).ConfigureAwait(false);
            }

            return new GraphEntityResolutionResult(tenants.Count, hard, fuzzy, auto, resolved);
        }

        public static double ExactValueFrequency(int nodesWithValue, int nodes)
        {
            var others = Math.Max(1, nodes - 2);
            var sharing = Math.Max(0, nodesWithValue - 2);

            return Math.Max(CloseAgreementU, (double)sharing / others);
        }

        public static string Fold(string value)
        {
            return SanctionTextFolding.Spaced(SanctionTextFolding.Fold(value)).Trim();
        }

        public static (string Level, double Weight, double Similarity)? Compare(string foldedA, string foldedB,
            double valueFrequency, double closeness)
        {
            if (foldedA.Length == 0 || foldedB.Length == 0)
            {
                return null;
            }

            if (string.Equals(foldedA, foldedB, StringComparison.Ordinal))
            {
                return ("Exact", FellegiSunter.AgreementWeight(ExactAgreementM,
                    FellegiSunter.TermFrequencyU(valueFrequency)), 1);
            }

            var similarity = Math.Max(FuzzyScorers.JaroWinkler(foldedA, foldedB),
                FuzzyScorers.TokenSort(foldedA, foldedB));

            return similarity >= closeness
                ? ("Close", FellegiSunter.AgreementWeight(CloseAgreementM, CloseAgreementU), similarity)
                : null;
        }

        private async Task<int> FuzzyAsync(DbContext dbContext, int tenant, CancellationToken token)
        {
            var inserted = 0;

            foreach (var key in options.FuzzyKeys ?? [])
            {
                var nodes = await new GraphNodeRepository(dbContext, tenant)
                    .GetValueByKeyOrderByIdAsync(key, options.MaximumNodesPerKey, token).ConfigureAwait(false);

                var folded = nodes.ToDictionary(n => n.Id, n => Fold(n.Value));
                var byValue = folded.Values.GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
                var postings = new Dictionary<string, List<long>>(StringComparer.Ordinal);

                foreach (var (id, text) in folded)
                {
                    foreach (var tokenText in SanctionTextFolding.Tokens(text).Distinct())
                    {
                        if (!postings.TryGetValue(tokenText, out var list))
                        {
                            postings[tokenText] = list = [];
                        }

                        list.Add(id);
                    }
                }

                var seen = new HashSet<(long, long)>();
                var repository = new GraphEntityMatchRepository(dbContext, tenant);

                foreach (var list in postings.Values.Where(l =>
                             l.Count >= 2 && l.Count <= options.MaximumTokenFrequency))
                {
                    for (var i = 0; i < list.Count; i++)
                    {
                        for (var j = i + 1; j < list.Count; j++)
                        {
                            var low = Math.Min(list[i], list[j]);
                            var high = Math.Max(list[i], list[j]);

                            if (!seen.Add((low, high)))
                            {
                                continue;
                            }

                            var a = folded[low];
                            var b = folded[high];
                            var frequency = ExactValueFrequency(byValue[a], folded.Count);
                            var comparison = Compare(a, b, frequency, options.ClosenessThreshold);

                            if (comparison is null)
                            {
                                continue;
                            }

                            var posterior = FellegiSunter.Posterior(1d / Math.Max(2, folded.Count),
                                [comparison.Value.Weight]);

                            if (posterior < options.MinimumPosterior)
                            {
                                continue;
                            }

                            var evidence = JsonSerializer.Serialize(new
                            {
                                field = key,
                                agreement = comparison.Value.Level,
                                similarity = Math.Round(comparison.Value.Similarity, 4),
                                weight = Math.Round(comparison.Value.Weight, 3),
                                a,
                                b
                            });

                            if (await repository.InsertIfNewAsync(new GraphEntityMatch
                                {
                                    TenantRegistryId = tenant,
                                    NodeIdA = low,
                                    NodeIdB = high,
                                    SourceId = (short)GraphEntityMatchSource.Fuzzy,
                                    Posterior = posterior,
                                    Evidence = evidence,
                                    DecisionId = (short)GraphEntityMatchDecision.Pending
                                }, token).ConfigureAwait(false))
                            {
                                inserted++;
                            }
                        }
                    }
                }
            }

            return inserted;
        }
    }
}