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

// ReSharper disable NotAccessedPositionalProperty.Global

namespace Jube.Engine.EntityAnalysisModelInvoke.Simulation
{
    using Data.Naming;
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Analytics.Aggregation;
    using Context.Extensions.AbstractionRulesWithSearchKeys;
    using Dictionary;
    using EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
    using Jube.Engine.EntityAnalysisModelInvoke.Simulation.Models;
    using log4net;
    using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
    using Parser.Models;

    public sealed record AbstractionSettings(
        int Id,
        string Name,
        string SearchKey,
        string SearchFunctionKey,
        int AggregationFunctionType,
        string IntervalType,
        int IntervalValue,
        bool EnableOffset,
        int OffsetType,
        int OffsetValue,
        int IterationOrderType = 1,
        string SearchFunctionParameters = null)
    {
        public static AbstractionSettings FromRecord(int id, string name, string searchKey, string searchFunctionKey,
            int? searchFunctionTypeId, string searchInterval, int? searchValue, bool? offset, int? offsetTypeId,
            int? offsetValue, int? iterationOrderId = null, string searchFunctionParameters = null)
        {
            return new AbstractionSettings(id, name == null ? null : TokenName.Escape(name), searchKey,
                searchFunctionKey,
                searchFunctionTypeId ?? 1, searchInterval ?? "d", searchInterval != null ? searchValue ?? 0 : 0,
                offset == true, offsetTypeId ?? 0, offsetValue ?? 0, iterationOrderId ?? 1,
                searchFunctionParameters);
        }

        public EntityAnalysisModelAbstractionRule ToEngineRule()
        {
            return new EntityAnalysisModelAbstractionRule
            {
                Id = Id,
                Name = Name,
                SearchKey = SearchKey,
                SearchFunctionKey = SearchFunctionKey,
                AbstractionRuleAggregationFunctionType = AggregationFunctionType,
                AbstractionRuleAggregationFunctionIntervalType = IntervalType,
                AbstractionHistoryIntervalValue = IntervalValue,
                EnableOffset = EnableOffset,
                OffsetType = OffsetType,
                OffsetValue = OffsetValue,
                IterationOrderType = IterationOrderType,
                AggregationFunction = AggregationParameters.Bind(AggregationFunctionType, SearchFunctionParameters),
                Search = true
            };
        }
    }

    public sealed record SearchKeySettings(
        string SearchKey,
        string TtlInterval,
        int TtlIntervalValue,
        int FetchLimit,
        bool CacheBacked);

    public sealed record AbstractionSimulationResult(
        int DocumentsEvaluated,
        int Matched,
        int InWindow,
        DateTime WindowFrom,
        DateTime WindowTo,
        bool WindowShortenedBySearchKey,
        double? Value,
        IReadOnlyList<DictionaryNoBoxing<string>> MatchedInWindow,
        Exception Error);

    public static class AbstractionAggregationSimulator
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(AbstractionAggregationSimulator));

        public static async Task<AbstractionSimulationResult> SimulateAsync(RuleParseResult parsed,
            AbstractionSettings rule, SearchKeySettings searchKey, RuleRunInputs current,
            IEnumerable<DictionaryNoBoxing<string>> history, DateTime referenceDate, string referenceDateName,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(parsed);
            ArgumentNullException.ThrowIfNull(rule);
            ArgumentNullException.ThrowIfNull(searchKey);
            ArgumentNullException.ThrowIfNull(current);

            if (!current.Data.ContainsKey(referenceDateName))
            {
                current.Data.TryAdd(referenceDateName, referenceDate);
            }

            var documents = history.ToList();
            documents.Add(current.Data);

            var windowFrom = AbstractionWindow.FromDate(rule.IntervalType, rule.IntervalValue, searchKey.TtlInterval,
                searchKey.TtlIntervalValue, referenceDate);
            var shortened = AbstractionWindow.SearchKeyShortensTheWindow(rule.IntervalType, rule.IntervalValue,
                searchKey.TtlInterval, searchKey.TtlIntervalValue, referenceDate);

            List<DictionaryNoBoxing<string>> inWindow;
            int matched;

            try
            {
                var engineRule = rule.ToEngineRule();

                engineRule.AbstractionRuleCompileDelegate = await RuleRunner.Sandbox
                    .GetDelegateAsync<EntityAnalysisModelAbstractionRule.Match>(parsed, token).ConfigureAwait(false);

                engineRule.UsesCursor = parsed.UsesCursor;

                var resolver = new AbstractionMatchResolver(documents, current.Data, current.Lists, current.Kvp, null,
                    log);

                (inWindow, matched) = await RuleRunner.Sandbox.RunAsync(() =>
                {
                    var resolved = resolver.Resolve(engineRule, referenceDateName, windowFrom, referenceDate,
                        out var matchedBeforeWindow, out _);

                    return (resolved, matchedBeforeWindow);
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return new AbstractionSimulationResult(documents.Count, 0, 0, windowFrom, referenceDate, shortened,
                    null, [], ex);
            }

            var value = EntityAnalysisModelAbstractionRuleAggregatorUtility.Aggregate(
                new EntityAnalysisModelInstanceEntryPayload { Payload = current.Data, ReferenceDate = referenceDate },
                new ConcurrentDictionary<int, List<DictionaryNoBoxing<string>>> { [rule.Id] = inWindow },
                rule.ToEngineRule(), log);

            return new AbstractionSimulationResult(documents.Count, matched, inWindow.Count, windowFrom,
                referenceDate, shortened, value, inWindow, null);
        }
    }
}