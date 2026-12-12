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

using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.Sanctions.Models;
using Newtonsoft.Json;
using System.Threading.Tasks;
using Jube.Cache;
using Jube.Cache.Resp.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Sanctions;
using Jube.TaskCancellation.TaskHelper;
using Jube.TaskCancellation.TaskHelper.Models;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions
{
    public static class SanctionsExtensions
    {
        public static async Task<Context> ExecuteSanctionsAsync(this Context context)
        {
            var stopwatch = Stopwatch.StartNew();
            var items = new Dictionary<string, TaskPerformance>();

            await IterateAndProcessAsync(context, context.EntityAnalysisModel.Services.CacheService, items)
                .ConfigureAwait(false);

            stopwatch.Stop();

            if (context.LogSampled)
            {
                var stages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages ??=
                    new InvokeStagePerformance();

                stages.Sanctions = new StageTiming<TaskPerformance>
                {
                    DurationMicroseconds = (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency)),
                    Items = items
                };
            }

            context.TraceLog($"has finished sanctions processing.");

            return context;
        }

        private static async Task IterateAndProcessAsync(Context context, CacheService cacheService,
            Dictionary<string, TaskPerformance> items)
        {
            context.TraceLog($"is starting Sanctions processing.");

            foreach (var entityAnalysisModelSanction in context.Snapshot
                         .EntityAnalysisModelSanctions)
            {
                context.TraceLog($"is evaluating Sanctions {entityAnalysisModelSanction.Name}.");

                var itemStopwatch = Stopwatch.StartNew();
                var startBytes = AllocationMeter.AllocatedBytes();

                try
                {
                    var before = await context.RaiseBeforeAsync<double?>(InlineScriptEventKind.Sanction,
                        entityAnalysisModelSanction.EntityAnalysisModelSanctionsId, null,
                        entityAnalysisModelSanction.Name).ConfigureAwait(false);

                    if (before.Cancel)
                    {
                        if (before.Value.HasValue)
                        {
                            AddToResponses(context, entityAnalysisModelSanction, before.Value.Value, string.Empty);
                        }
                    }
                    else
                    {
                        await EvaluateAsync(context, cacheService, entityAnalysisModelSanction)
                            .ConfigureAwait(false);
                    }

                    await ApplyAfterEventAsync(context, entityAnalysisModelSanction).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    context.Log.Error(
                        $"Entity Invoke: GUID {context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} has seen an error in sanctions checking as {ex}.");
                }
                finally
                {
                    itemStopwatch.Stop();
                    var allocated = AllocationMeter.AllocatedBytes() - startBytes;

                    items[entityAnalysisModelSanction.Name] = new TaskPerformance(
                        (long)(itemStopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency)),
                        Math.Max(allocated, 0));
                }
            }
        }

        private static async Task EvaluateAsync(Context context, CacheService cacheService,
            EntityAnalysisModelSanction entityAnalysisModelSanction)
        {
            if (context.EntityAnalysisModelInstanceEntryPayload.Payload.ContainsKey(entityAnalysisModelSanction
                    .MultipartStringDataName))
            {
                context.TraceLog($"is about to look for Sanctions Match in the Cache.");

                var multiPartStringValue = context.EntityAnalysisModelInstanceEntryPayload.Payload
                    [entityAnalysisModelSanction.MultipartStringDataName].AsString();

                var sanction =
                    await LookupFromCacheAsync(context, cacheService, multiPartStringValue,
                        entityAnalysisModelSanction).ConfigureAwait(false);

                var foundCacheSanctionsAndNotExpired = false;

                if (sanction != null)
                {
                    foundCacheSanctionsAndNotExpired = TestIfSanctionHasExpiredAndFound(context, sanction,
                        multiPartStringValue, entityAnalysisModelSanction);
                }
                else
                {
                    context.TraceLog(
                        $"has extracted multi part string name value as {multiPartStringValue} cache is not available.");
                }

                if (foundCacheSanctionsAndNotExpired)
                {
                    if (sanction.Value.HasValue)
                    {
                        AddToResponses(context, entityAnalysisModelSanction, sanction.Value.Value,
                            multiPartStringValue);

                        AddCachedMatchDetail(context, entityAnalysisModelSanction, sanction.MatchesJson);

                        context.TraceLog(
                            $"has extracted multi part string name value as {multiPartStringValue} from cache and is continuing to the next configured Sanctions check.");

                        return;
                    }

                    context.TraceLog(
                        $"has extracted multi part string name value as {multiPartStringValue} from cache but the value is null.");
                }

                var aggregateLevenshteinDistance = CalculateSanctionAndUpsertCache(context, cacheService,
                    entityAnalysisModelSanction, multiPartStringValue,
                    entityAnalysisModelSanction.AggregationTypeId);

                if (!aggregateLevenshteinDistance.HasValue)
                {
                    context.TraceLog(
                        $"has extracted multi part string name value as {multiPartStringValue} does not have a value which means no match.");

                    return;
                }

                AddToResponses(context, entityAnalysisModelSanction, aggregateLevenshteinDistance.Value,
                    multiPartStringValue);

                context.TraceLog(
                    $"has extracted multi part string name value as {multiPartStringValue} recalculated as {aggregateLevenshteinDistance} and is continuing to the next configured Sanctions check.");

                return;
            }

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} but could not find it in the payload.");
        }

        private static async ValueTask ApplyAfterEventAsync(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction)
        {
            if (!context.HasEvent(InlineScriptEventKind.Sanction, EventPhase.After))
            {
                return;
            }

            var sanctions = context.EntityAnalysisModelInstanceEntryPayload.Sanction;

            double? computed = sanctions.TryGetValue(entityAnalysisModelSanction.Name, out var existing)
                ? existing
                : null;

            var after = await context.RaiseAfterAsync(InlineScriptEventKind.Sanction,
                    entityAnalysisModelSanction.EntityAnalysisModelSanctionsId, null,
                    entityAnalysisModelSanction.Name, computed)
                .ConfigureAwait(false);

            if (after.Cancel || !after.Value.HasValue)
            {
                sanctions.Remove(entityAnalysisModelSanction.Name);
                context.EntityAnalysisModelInstanceEntryPayload.SanctionMatch?.Remove(entityAnalysisModelSanction.Name);

                return;
            }

            sanctions[entityAnalysisModelSanction.Name] = after.Value.Value;
        }

        private static double? CalculateSanctionAndUpsertCache(Context context, CacheService cacheService,
            EntityAnalysisModelSanction entityAnalysisModelSanction, string multiPartStringValue,
            byte aggregationTypeId)
        {
            var sanctionEntryReturns =
                FindAllDistanceMatches(context, entityAnalysisModelSanction, multiPartStringValue);

            double? aggregateLevenshteinDistance = null;
            string matchesJson = null;

            if (sanctionEntryReturns.Count == 0)
            {
                context.TraceLog(
                    $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} found no matches.");
            }
            else
            {
                aggregateLevenshteinDistance = aggregationTypeId switch
                {
                    1 => CalculateSumDistance(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    2 => CalculateAverageDistance(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    3 => CalculateCountDistance(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    4 => CalculateMaxDistance(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    5 => CalculateMinDistance(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    6 => CalculateFirstDistance(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    7 => CalculateLastDistance(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    8 => CalculateSanctionConfidence(context, entityAnalysisModelSanction, sanctionEntryReturns),
                    _ => CalculateAverageDistance(context, entityAnalysisModelSanction, sanctionEntryReturns)
                };

                if (aggregateLevenshteinDistance.HasValue)
                {
                    AddToResponses(context, entityAnalysisModelSanction, aggregateLevenshteinDistance.Value,
                        multiPartStringValue);

                    matchesJson = AddMatchDetail(context, entityAnalysisModelSanction, sanctionEntryReturns);
                }
                else
                {
                    context.TraceLog(
                        $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} found no matches when calculating distance.");
                }
            }

            if (aggregateLevenshteinDistance.HasValue)
            {
                context.TraceLog(
                    $"has constructed a cache payload as Distance of {aggregateLevenshteinDistance}, MultiPartString of {multiPartStringValue} and a created date of now. Will upsert it in cache.");

                UpsertSanctionInCache(context, cacheService, multiPartStringValue, entityAnalysisModelSanction,
                    aggregateLevenshteinDistance.Value, matchesJson);
            }
            else
            {
                context.TraceLog(
                    $"is evaluating Sanctions {entityAnalysisModelSanction.Name} found no match, so is deliberately not writing a cache entry for {multiPartStringValue}.");
            }

            return aggregateLevenshteinDistance;
        }

        private static void UpsertSanctionInCache(Context context, CacheService cacheService,
            string multiPartStringValue, EntityAnalysisModelSanction entityAnalysisModelSanction,
            double aggregateLevenshteinDistance, string matchesJson)
        {
            if (!context.Effects.Allows(ReplayEffect.SanctionsCacheWrite))
            {
                context.TraceLog($"is reprocessing, so the sanctions cache is not written.");

                return;
            }

            context.TraceLog($"is about to insert cache payload.");

            var write = TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(
                TaskType.CacheSanctionInsertAsync, async () => await cacheService.CacheSanctionRepository.InsertAsync(
                        context.EntityAnalysisModel.Instance.TenantRegistryId,
                        context.EntityAnalysisModel.Instance.Guid,
                        BuildCacheVariant(context, entityAnalysisModelSanction),
                        multiPartStringValue,
                        entityAnalysisModelSanction.Distance, aggregateLevenshteinDistance, matchesJson)
                    .ConfigureAwait(false),
                context.Log);

            lock (context.PendingWriteTasks)
            {
                context.PendingWriteTasks.Add(write);
            }

            context.TraceLog($"has inserted cache payload.");
        }

        private static int MatchDetailMaximum(Context context)
        {
            return int.TryParse(context.Environment?.AppSettings("SanctionMatchDetailMaximum"), out var maximum)
                ? Math.Clamp(maximum, 0, 50)
                : 5;
        }

        private static string AddMatchDetail(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> matches)
        {
            var maximum = MatchDetailMaximum(context);

            if (maximum == 0 || matches.Count == 0)
            {
                return null;
            }

            var detail = matches
                .OrderBy(m => m.LevenshteinDistance)
                .ThenBy(m => m.SanctionEntry.SanctionEntryId)
                .Take(maximum)
                .Select(m => new SanctionMatchDetail
                {
                    Id = m.SanctionEntry.SanctionEntryId,
                    Source = m.SanctionEntry.SanctionEntrySourceId,
                    Reference = m.SanctionEntry.SanctionEntryReference,
                    Value = string.Join(' ', m.SanctionEntry.SanctionElementValue),
                    Distance = m.LevenshteinDistance
                })
                .ToList();

            context.EntityAnalysisModelInstanceEntryPayload.SanctionMatch ??= [];
            context.EntityAnalysisModelInstanceEntryPayload.SanctionMatch[entityAnalysisModelSanction.Name] = detail;

            return JsonConvert.SerializeObject(detail);
        }

        private static void AddCachedMatchDetail(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, string matchesJson)
        {
            if (string.IsNullOrEmpty(matchesJson) || MatchDetailMaximum(context) == 0)
            {
                return;
            }

            try
            {
                var detail = JsonConvert.DeserializeObject<List<SanctionMatchDetail>>(matchesJson);

                if (detail is not { Count: > 0 })
                {
                    return;
                }

                context.EntityAnalysisModelInstanceEntryPayload.SanctionMatch ??= [];
                context.EntityAnalysisModelInstanceEntryPayload.SanctionMatch[entityAnalysisModelSanction.Name] =
                    [.. detail.Take(MatchDetailMaximum(context))];
            }
            catch (JsonException ex)
            {
                context.Log.Warn($"Sanctions cached match detail could not be read: {ex.Message}");
            }
        }

        private static (double? MaxDistanceRatio, double? MaxCoverageRatio) ResolveRatios(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction)
        {
            var maxDistanceRatio = entityAnalysisModelSanction.MaxDistanceRatio ??
                                   LevenshteinDistance.ParseNullableDistanceRatio(
                                       context.Environment.AppSettings("SanctionsLevenshteinMaxDistanceRatio"));

            var maxCoverageRatio = entityAnalysisModelSanction.MaxCoverageRatio ??
                                   LevenshteinDistance.ParseNullableCoverageRatio(
                                       context.Environment.AppSettings("SanctionsLevenshteinMaxCoverageRatio"));

            return (maxDistanceRatio, maxCoverageRatio);
        }

        public static string BuildCacheVariant(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction)
        {
            var (maxDistanceRatio, maxCoverageRatio) = ResolveRatios(context, entityAnalysisModelSanction);

            return string.Create(CultureInfo.InvariantCulture,
                $"{entityAnalysisModelSanction.Name}|{entityAnalysisModelSanction.AggregationTypeId}|{maxDistanceRatio}|{maxCoverageRatio}|{entityAnalysisModelSanction.MatchAlgorithmId}|{entityAnalysisModelSanction.MinimumSimilarity}|{entityAnalysisModelSanction.Transliterate}|{SanctionExemptionSet.Shared.Fingerprint(context.EntityAnalysisModel.Instance.TenantRegistryId)}");
        }

        private static List<SanctionEntryReturn> FindAllDistanceMatches(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, string multiPartStringValue)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and is about to execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance}.");

            var (maxDistanceRatio, maxCoverageRatio) = ResolveRatios(context, entityAnalysisModelSanction);

            var sanctionEntryReturns = new LevenshteinDistance(maxDistanceRatio, maxCoverageRatio,
                    new SanctionMatchOptions(entityAnalysisModelSanction.MatchAlgorithmId,
                        entityAnalysisModelSanction.MinimumSimilarity, entityAnalysisModelSanction.Transliterate))
                .CheckMultipartString(
                    multiPartStringValue,
                    entityAnalysisModelSanction.Distance, context.EntityAnalysisModel.Dependencies.SanctionsEntries,
                    context.EntityAnalysisModel.Dependencies.SanctionsStopTokens);

            var tenantRegistryId = context.EntityAnalysisModel.Instance.TenantRegistryId;
            var now = DateTime.UtcNow;

            sanctionEntryReturns.RemoveAll(m => SanctionExemptionSet.Shared.IsExempt(tenantRegistryId,
                multiPartStringValue, m.SanctionEntry.SanctionEntrySourceId, m.SanctionEntry.SanctionEntryReference,
                now));

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} and found {sanctionEntryReturns.Count} matches.");

            return sanctionEntryReturns;
        }

        private static double? CalculateSumDistance(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> sanctionEntryReturns)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} is about to calculate the sum.");

            var sumLevenshteinDistance = SanctionAggregationCalculator.CalculateSum(sanctionEntryReturns);

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} has a sum of {sumLevenshteinDistance}.");

            return sumLevenshteinDistance;
        }

        private static double? CalculateFirstDistance(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> sanctionEntryReturns)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} is about to calculate the first.");

            var firstLevenshteinDistance = SanctionAggregationCalculator.CalculateFirst(sanctionEntryReturns);

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} has a first of {firstLevenshteinDistance}.");

            return firstLevenshteinDistance;
        }

        private static double? CalculateLastDistance(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> sanctionEntryReturns)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} is about to calculate the last.");

            var lastLevenshteinDistance = SanctionAggregationCalculator.CalculateLast(sanctionEntryReturns);

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} has a last of {lastLevenshteinDistance}.");

            return lastLevenshteinDistance;
        }

        private static double? CalculateMinDistance(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> sanctionEntryReturns)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} is about to calculate the min.");

            var minLevenshteinDistance = SanctionAggregationCalculator.CalculateMin(sanctionEntryReturns);

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} has a min of {minLevenshteinDistance}.");

            return minLevenshteinDistance;
        }

        private static double? CalculateMaxDistance(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> sanctionEntryReturns)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} is about to calculate the max.");

            var maxLevenshteinDistance = SanctionAggregationCalculator.CalculateMax(sanctionEntryReturns);

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} has a max of {maxLevenshteinDistance}.");

            return maxLevenshteinDistance;
        }

        private static double? CalculateCountDistance(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> sanctionEntryReturns)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} is about to calculate the count.");

            var countLevenshteinDistance = SanctionAggregationCalculator.CalculateCount(sanctionEntryReturns);

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} has a count of {countLevenshteinDistance}.");

            return countLevenshteinDistance;
        }

        private static double? CalculateAverageDistance(Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction, List<SanctionEntryReturn> sanctionEntryReturns)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} is about to calculate the average.");

            var averageLevenshteinDistance = SanctionAggregationCalculator.CalculateAverage(sanctionEntryReturns);

            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} and finished execute the fuzzy logic with a distance of {entityAnalysisModelSanction.Distance} has calculated average as {averageLevenshteinDistance}.");

            return averageLevenshteinDistance;
        }

        private static double? CalculateSanctionConfidence(
            Context context,
            EntityAnalysisModelSanction entityAnalysisModelSanction,
            List<SanctionEntryReturn> sanctionEntryReturns)
        {
            LogInfo(context, entityAnalysisModelSanction, "is about to calculate confidence");

            var confidence = SanctionAggregationCalculator.CalculateConfidence(sanctionEntryReturns);

            LogInfo(context, entityAnalysisModelSanction,
                confidence.HasValue
                    ? $"across {sanctionEntryReturns?.Count} candidates confidence calculated as {confidence}"
                    : "has no candidate returns, confidence cannot be calculated");

            return confidence;
        }

        private static void LogInfo(
            Context context, EntityAnalysisModelSanction entityAnalysisModelSanction, string message)
        {
            context.TraceLog(
                $"is evaluating Sanctions {entityAnalysisModelSanction.Name} "
                + $"with a distance of {entityAnalysisModelSanction.Distance} {message}.");
        }

        private static void AddToResponses(Context context, EntityAnalysisModelSanction entityAnalysisModelSanction,
            double value, string multiPartStringValue)
        {
            if (!context.EntityAnalysisModelInstanceEntryPayload.Sanction.TryAdd(entityAnalysisModelSanction.Name,
                    value))
            {
                return;
            }

            context.TraceLog(
                $"has extracted multi part string name value as {multiPartStringValue} is adding cache value of {value} to processing. Reprocessing will not take place.");
        }

        private static bool TestIfSanctionHasExpiredAndFound(Context context, CacheSanction sanction,
            string multiPartStringValue, EntityAnalysisModelSanction entityAnalysisModelSanction)
        {
            bool foundCacheSanctions;
            var deleteLineCacheKeys = sanction.CreatedDate;

            context.TraceLog(
                $"has extracted multi part string name value as {multiPartStringValue} has a cache interval of {entityAnalysisModelSanction.CacheInterval} and value of {entityAnalysisModelSanction.CacheValue}.");

            deleteLineCacheKeys = entityAnalysisModelSanction.CacheInterval switch
            {
                's' => deleteLineCacheKeys.AddSeconds(
                    entityAnalysisModelSanction.CacheValue),
                'n' => deleteLineCacheKeys.AddMinutes(
                    entityAnalysisModelSanction.CacheValue),
                'h' => deleteLineCacheKeys.AddHours(entityAnalysisModelSanction.CacheValue),
                _ => deleteLineCacheKeys.AddDays(entityAnalysisModelSanction.CacheValue)
            };

            context.TraceLog(
                $"has extracted multi part string name value as {multiPartStringValue} has an expiry date of {deleteLineCacheKeys}");

            if (deleteLineCacheKeys <= DateTime.UtcNow)
            {
                foundCacheSanctions = false;

                context.TraceLog(
                    $"has extracted multi part string name value as {multiPartStringValue} cache is not available because of expiration.");
            }
            else
            {
                foundCacheSanctions = true;

                context.TraceLog(
                    $"has extracted multi part string name value as {multiPartStringValue} cache is available.");
            }

            return foundCacheSanctions;
        }

        private static async Task<CacheSanction> LookupFromCacheAsync(Context context,
            CacheService cacheService, string multiPartStringValue,
            EntityAnalysisModelSanction entityAnalysisModelSanction)
        {
            var sanction = await cacheService.CacheSanctionRepository
                .GetByMultiPartStringDistanceThresholdAsync(
                    context.EntityAnalysisModel.Instance.TenantRegistryId,
                    context.EntityAnalysisModel.Instance.Guid,
                    BuildCacheVariant(context, entityAnalysisModelSanction), multiPartStringValue,
                    entityAnalysisModelSanction.Distance
                ).ConfigureAwait(false);

            context.TraceLog(
                $"has extracted multi part string name value as {multiPartStringValue} and has found sanction as {sanction != null}.");

            return sanction;
        }
    }
}