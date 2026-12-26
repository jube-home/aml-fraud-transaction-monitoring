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

using Jube.Cache.Observability;
using Jube.Cache.Resp.Interfaces;
using Jube.Cache.Resp.Serialization;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dictionary;
using Jube.Extensions;
using Jube.ResilientRespConnection.Interfaces;
using Jube.TaskCancellation.TaskHelper;
using Jube.TaskCancellation.TaskHelper.Models;
using log4net;
using MessagePack;
using StackExchange.Redis;
using CachePayloadLatest = Jube.Cache.Resp.Models.CachePayloadLatest;
using Exception = System.Exception;

namespace Jube.Cache.Resp
{
    public class CachePayloadLatestRepository(
        Func<string> postgresConnectionString,
        IHybridResilientRespDatabase resilientRespResilientRespDatabase,
        ILog log,
        int scanPageSize = 10000) : ICachePayloadLatestRepository
    {
        public CachePayloadLatestRepository(string postgresConnectionString,
            IHybridResilientRespDatabase resilientRespResilientRespDatabase, ILog log, int scanPageSize = 10000)
            : this(() => postgresConnectionString, resilientRespResilientRespDatabase, log, scanPageSize)
        {
        }

        public Task UpsertAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            DateTime referenceDate, Guid entityAnalysisModelInstanceEntryGuid, string entryKey, string entryKeyValue)
        {
            return CacheDiagnostics.RecordAsync("CachePayloadLatestRepository.UpsertAsync", async () =>
            {
                try
                {
                    var cachePayloadLatest = new CachePayloadLatest
                    {
                        Key = $"Payload:{tenantRegistryId}:{entityAnalysisModelGuid:N}",
                        Field = entityAnalysisModelInstanceEntryGuid.ToString(),
                        ReferenceDate = referenceDate,
                        ReclassificationCount = 0,
                        ReclassificationDate = null,
                        UpdatedDate = DateTime.UtcNow
                    };

                    await UpsertMessagePackAsync(tenantRegistryId, entityAnalysisModelGuid, entryKey, entryKeyValue,
                        cachePayloadLatest, referenceDate).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");
                }
            });
        }

        public Task UpsertAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            DictionaryNoBoxing<int> payload,
            DateTime referenceDate,
            Guid entityAnalysisModelInstanceEntryGuid, string entryKey, string entryKeyValue)
        {
            return CacheDiagnostics.RecordAsync("CachePayloadLatestRepository.UpsertAsync", async () =>
            {
                try
                {
                    var cachePayloadLatest = new CachePayloadLatest
                    {
                        Key =
                            $"Payload:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{entityAnalysisModelInstanceEntryGuid:N}",
                        ReferenceDate = referenceDate,
                        ReclassificationCount = 0,
                        ReclassificationDate = null,
                        UpdatedDate = DateTime.UtcNow
                    };

                    await UpsertMessagePackAsync(tenantRegistryId, entityAnalysisModelGuid, entryKey, entryKeyValue,
                        cachePayloadLatest, referenceDate).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");
                }
            });
        }

        public Task<List<string>> GetDistinctKeysPreferReplicaAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            string key, DateTime dateFrom, DateTime dateTo)
        {
            return CacheDiagnostics.RecordAsync("CachePayloadLatestRepository.GetDistinctKeysPreferReplicaAsync",
                async () =>
                {
                    var values = new List<string>();

                    try
                    {
                        var respKey = $"PayloadLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{key}";

                        await foreach (var hashEntry in resilientRespResilientRespDatabase.HashScanAsync(respKey,
                                           pageSize: scanPageSize, flags: CommandFlags.PreferReplica))
                        {
                            var unpacked = MessagePackSerializer
                                .Deserialize<CachePayloadLatest>(hashEntry.Value,
                                    MessagePackSerializerOptionsHelper
                                        .ContractlessStandardResolverWithCompressionMessagePackSerializerOptions(true));

                            if (unpacked.UpdatedDate >= dateFrom && unpacked.UpdatedDate <= dateTo)
                            {
                                values.Add(hashEntry.Name);
                            }
                        }
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        log.Error($"Cache RESP: Has created an exception as {ex}.");
                    }

                    return values;
                });
        }

        public Task<List<string>> GetDistinctKeysPreferReplicaAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            string key,
            DateTime dateBefore)
        {
            return CacheDiagnostics.RecordAsync("CachePayloadLatestRepository.GetDistinctKeysPreferReplicaAsync",
                async () =>
                {
                    var values = new List<string>();

                    try
                    {
                        var respKey = $"PayloadLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{key}";

                        await foreach (var hashEntry in resilientRespResilientRespDatabase.HashScanAsync(respKey,
                                           pageSize: scanPageSize, flags: CommandFlags.PreferReplica))
                        {
                            var unpacked = MessagePackSerializer
                                .Deserialize<CachePayloadLatest>(hashEntry.Value,
                                    MessagePackSerializerOptionsHelper
                                        .ContractlessStandardResolverWithCompressionMessagePackSerializerOptions(true));

                            if (unpacked.UpdatedDate <= dateBefore)
                            {
                                values.Add(hashEntry.Name);
                            }
                        }
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        log.Error($"Cache RESP: Has created an exception as {ex}.");
                    }

                    return values;
                });
        }

        public Task<List<string>> GetDistinctKeysPreferReplicaAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            string key)
        {
            return CacheDiagnostics.RecordAsync("CachePayloadLatestRepository.GetDistinctKeysPreferReplicaAsync",
                async () =>
                {
                    var values = new List<string>();

                    try
                    {
                        var respKey = $"PayloadLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{key}";

                        await foreach (var hashEntry in resilientRespResilientRespDatabase.HashScanAsync(respKey,
                                           pageSize: scanPageSize, flags: CommandFlags.PreferReplica))
                        {
                            values.Add(hashEntry.Name);
                        }
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        log.Error($"Cache RESP: Has created an exception as {ex}.");
                    }

                    return values;
                });
        }

        public Task DeleteByReferenceDateAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            DateTime referenceDate, DateTime thresholdReferenceDate, int limit,
            List<(string name, string interval, int intervalValue)> searchKeys)
        {
            return CacheDiagnostics.RecordAsync("CachePayloadLatestRepository.DeleteByReferenceDateAsync", () =>
                DeleteExpiredReferenceDateLatestPreferReplicaAsync(tenantRegistryId, entityAnalysisModelGuid,
                    referenceDate, thresholdReferenceDate, limit, searchKeys));
        }

        private async Task UpsertMessagePackAsync(int tenantRegistryId, Guid entityAnalysisModelGuid, string entryKey,
            string entryKeyValue, CachePayloadLatest cachePayloadLatest, DateTime referenceDate)
        {
            try
            {
                using var ms = new MemoryStream();

                await MessagePackSerializer.SerializeAsync(ms, cachePayloadLatest,
                        MessagePackSerializerOptionsHelper
                            .ContractlessStandardResolverWithCompressionMessagePackSerializerOptions(true))
                    .ConfigureAwait(false);

                var respKeyPayloadLatest =
                    $"PayloadLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{entryKey}";

                var respKeyReferenceDateLatest =
                    $"ReferenceDateLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{entryKey}";

                var respKeyPayloadLatestReferenceDate =
                    $"ReferenceDateLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}";

                var respHSetKey = $"{entryKeyValue}";
                var referenceDateTimestamp = referenceDate.ToUnixTimeMilliSeconds();
                var bytes = ms.ToArray();

                var updateLatestTask =
                    resilientRespResilientRespDatabase.SortedSetUpdateAsync(respKeyReferenceDateLatest, respHSetKey,
                        referenceDateTimestamp);

                await resilientRespResilientRespDatabase.HashSetAsync(respKeyPayloadLatestReferenceDate, entryKey,
                    referenceDateTimestamp);
                await resilientRespResilientRespDatabase.HashSetAsync(respKeyPayloadLatest, respHSetKey, bytes);

                await updateLatestTask;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"Cache RESP: Has created an exception as {ex}.");
            }
        }

        internal async Task DeleteExpiredReferenceDateLatestPreferReplicaAsync(int tenantRegistryId,
            Guid entityAnalysisModelGuid,
            DateTime referenceDate, DateTime thresholdReferenceDate, int limit,
            List<(string name, string interval, int intervalValue)> searchKeys = null)
        {
            var respKeyLatestReferenceDate = $"ReferenceDateLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}";

            await foreach (var latestCount in resilientRespResilientRespDatabase.HashScanAsync(
                               respKeyLatestReferenceDate, pageSize: scanPageSize, flags: CommandFlags.PreferReplica))
            {
                var respKey = $"ReferenceDateLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{latestCount.Name}";
                var searchKeyOverride = searchKeys?.FirstOrDefault(k => k.name == latestCount.Name);

                var effectiveThreshold = searchKeyOverride is { name: not null }
                    ? ApplySearchKeyTtlInterval(referenceDate, searchKeyOverride.Value.interval,
                        searchKeyOverride.Value.intervalValue)
                    : thresholdReferenceDate;

                var referenceDateTimestampThreshold = effectiveThreshold.ToUnixTimeMilliSeconds();

                while (true)
                {
                    var expiredSortedSetEntries = await resilientRespResilientRespDatabase
                        .SortedSetRangeByScoreWithScoresAsync(
                            respKey,
                            long.MinValue,
                            referenceDateTimestampThreshold,
                            skip: 0,
                            take: limit,
                            flags: CommandFlags.PreferReplica
                        ).ConfigureAwait(false);

                    if (expiredSortedSetEntries.Length == 0)
                    {
                        break;
                    }

                    var sortedSetExpiredCount = expiredSortedSetEntries.Length;
                    var expiredSortedSetMinTimestamp = (long)expiredSortedSetEntries.FirstOrDefault().Score;
                    var expiredSortedSetMaxTimestamp = (long)expiredSortedSetEntries.LastOrDefault().Score;

                    var dbContext =
                        DataConnectionDbContext.GetResilientDbContextDataConnection(postgresConnectionString(), log);

                    try
                    {
                        var cachePayloadLatestRemovalBatchRepository =
                            new CachePayloadLatestRemovalBatchRepository(dbContext);

                        var cachePayloadLatestRemovalBatch = await cachePayloadLatestRemovalBatchRepository.InsertAsync(
                            new CachePayloadLatestRemovalBatch
                            {
                                EntityAnalysisModelGuid = entityAnalysisModelGuid,
                                ReferenceDate = referenceDate,
                                Key = latestCount.Name,
                                ExpiredSortedSetCount = sortedSetExpiredCount,
                                FirstExpiredSortedSetReferenceDate =
                                    expiredSortedSetMinTimestamp.FromUnixTimeMilliSeconds(),
                                LastExpiredSortedSetReferenceDate =
                                    expiredSortedSetMaxTimestamp.FromUnixTimeMilliSeconds()
                            });

                        var bulkInsertEntries = expiredSortedSetEntries.Select(expiredSortedSetEntry =>
                                new CachePayloadLatestRemovalBatchEntry
                                {
                                    CachePayloadLatestRemovalBatchId = cachePayloadLatestRemovalBatch.Id,
                                    Value = expiredSortedSetEntry.Element,
                                    ReferenceDate = ((long)expiredSortedSetEntry.Score).FromUnixTimeMilliSeconds()
                                })
                            .ToList();

                        var respValuesToDelete =
                            expiredSortedSetEntries.Select(s => new RedisValue(s.Element)).ToArray();

                        var cachePayloadLatestRemovalBatchEntryRepository =
                            new CachePayloadLatestRemovalBatchKeyEntryRepository(dbContext);

                        var tasks = new List<Task<TimedTaskResult>>
                        {
                            TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(
                                TaskType.SortedSetRemoveReferenceDateLatest,
                                async () => await BatchSortedSetRemoveAsync(resilientRespResilientRespDatabase,
                                    respKey, [.. respValuesToDelete])),
                            TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(TaskType.HashDeletePayloadLatest,
                                async () => await BatchHashDeleteAsync(resilientRespResilientRespDatabase,
                                    $"PayloadLatest:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{latestCount.Name}",
                                    respValuesToDelete))
                        };

                        var completedTasks = await Task.WhenAll(tasks).ConfigureAwait(false);

                        await TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(
                            TaskType.BulkInsertCachePayloadLatestRemovalBatchEntry,
                            async () =>
                                await cachePayloadLatestRemovalBatchEntryRepository.BulkCopyAsync(bulkInsertEntries));

                        var cachePayloadLatestRemovalBatchResponseTimeRepository =
                            new CachePayloadLatestRemovalBatchResponseTimeRepository(dbContext);

                        // ReSharper disable once MethodSupportsCancellation
                        await cachePayloadLatestRemovalBatchResponseTimeRepository.BulkCopyAsync(
                            AggregateResponseTimesForBulkInsert(completedTasks, cachePayloadLatestRemovalBatch));

                        await cachePayloadLatestRemovalBatchRepository.FinishAsync(cachePayloadLatestRemovalBatch.Id);
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        log.Error($"DeleteExpiredReferenceDateLatestAsync has created an error {ex}");
                    }
                    finally
                    {
                        try
                        {
                            await dbContext.CloseAsync();
                        }
                        finally
                        {
                            await dbContext.DisposeAsync();
                        }
                    }

                    if (expiredSortedSetEntries.Length < limit)
                    {
                        break;
                    }
                }
            }
        }

        internal static async Task BatchSortedSetRemoveAsync(IHybridResilientRespDatabase db, RedisKey key,
            IEnumerable<RedisValue> values)
        {
            const int batchSize = 1000;
            var valuesArray = values.ToArray();

            for (var i = 0; i < valuesArray.Length; i += batchSize)
            {
                var batch = valuesArray.Skip(i).Take(batchSize).ToArray();
                await db.SortedSetRemoveAsync(key, batch).ConfigureAwait(false);
                await Task.Yield();
                await Task.Delay(1);
            }
        }

        internal static async Task BatchHashDeleteAsync(IHybridResilientRespDatabase db, RedisKey key,
            IEnumerable<RedisValue> fields)
        {
            const int batchSize = 1000;
            var fieldsArray = fields.ToArray();

            for (var i = 0; i < fieldsArray.Length; i += batchSize)
            {
                var batch = fieldsArray.Skip(i).Take(batchSize).ToArray();
                await db.HashDeleteAsync(key, batch).ConfigureAwait(false);
                await Task.Yield();
                await Task.Delay(1);
            }
        }

        internal static DateTime ApplySearchKeyTtlInterval(DateTime referenceDate, string interval, int intervalValue)
        {
            return interval switch
            {
                "d" => referenceDate.AddDays((double)intervalValue * -1),
                "h" => referenceDate.AddHours((double)intervalValue * -1),
                "n" => referenceDate.AddMinutes((double)intervalValue * -1),
                "s" => referenceDate.AddSeconds((double)intervalValue * -1),
                "m" => referenceDate.AddMonths(intervalValue * -1),
                "y" => referenceDate.AddYears(intervalValue * -1),
                _ => referenceDate.AddDays((double)intervalValue * -1)
            };
        }

        internal static List<CachePayloadLatestRemovalBatchResponseTime> AggregateResponseTimesForBulkInsert(
            TimedTaskResult[] tasks, CachePayloadLatestRemovalBatch cachePayloadLatestRemovalBatch)
        {
            var groupByComputeTime = tasks.GroupBy(g => g.TaskType).Select(s =>
                new CachePayloadLatestRemovalBatchResponseTime
                {
                    TaskTypeId = (int)s.Key,
                    ResponseTime = s.Sum(a => a.ComputeTime),
                    CachePayloadLatestRemovalBatchId = cachePayloadLatestRemovalBatch.Id
                }).ToList();

            return groupByComputeTime;
        }
    }
}