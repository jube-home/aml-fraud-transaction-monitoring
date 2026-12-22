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
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "Timing and allocation for each asynchronous cache task a model performed, split by whether it was reading or writing. This is where Redis or Postgres cache cost is attributed task by task.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelTaskPerformanceCounter")]
    [TableIndex("IX_EntityAnalysisModelTaskPerformanceCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_EntityAnalysisModelTaskPerformanceCounter_DirectionId", ["DirectionId"])]
    [TableIndex("IX_EntityAnalysisModelTaskPerformanceCounter_EntityAnalysisMode", ["EntityAnalysisModelGuid"])]
    [TableIndex("IX_EntityAnalysisModelTaskPerformanceCounter_TaskTypeId", ["TaskTypeId"])]
    public class EntityAnalysisModelTaskPerformanceCounter
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Whether the task being timed was reading from or writing to the cache. 1=Read, 2=Write.")]
        [Key(2)]
        public int? DirectionId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Which asynchronous engine task the timing was recorded against, from the TaskType enumeration. 1=SanctionsAsync, 3=TtlCountersAsync, 4=AbstractionRulesWithSearchKeysAsync, 5=CachePayloadLatestUpsertAsync, 6=CachePayloadUpsertAsync, 7=CachePayloadInsertAsync, 8=CacheTtlCounterEntryUpsertAsync, 9=CacheTtlCounterEntryIncrementAsync, 13=ExecuteTimeToLiveCounterIterationAsync, 15=CacheSanctionInsertAsync, 16=ExecuteAbstractionRulesWithSearchKeyAsync, 17=BulkInsertCachePayloadRemovalBatchEntry, 18=SortedSetRemoveReferenceDate, 19=SetRemoveAsync, 20=PublishAsync, 21=HashDecrementBytes, 22=HashDecrementCount, 23=HashDeletePayload, 24=HashDeletePayloadBulk, 25=AppendBulkCleanupOfPayloadGuids, 26=SortedSetRemoveReferenceDateLatest, 28=HashDeletePayloadLatest, 30=ProcessTtlCounterDeprecation, 31=BulkInsertTtlCounterEntryRemovalBatchResponseTime, 32=BulkInsertCachePayloadLatestRemovalBatchEntry, 33=SortedSetLruJournalRemove, 34=BulkTtlCounterIdempotencyRemovalBatchEntry, 35=UpsertReferenceDateAsync, 36=InlineFunction, 37=InlineScript, 38=Gateway, 39=HttpAdaptation. 2, 10, 11, 12, 14, 27 and 29 are not defined and never written.")]
        [Key(3)]
        public int? TaskTypeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(4)]
        public long? TotalMicroseconds { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? MinMicroseconds { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? MaxMicroseconds { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? TotalAllocatedBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(8)]
        public long? MinAllocatedBytes { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? MaxAllocatedBytes { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? InvokeCount { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(12)]
        public string Instance { get; set; }

        [Association(ThisKey = "EntityAnalysisModelGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(13)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }
    }
}