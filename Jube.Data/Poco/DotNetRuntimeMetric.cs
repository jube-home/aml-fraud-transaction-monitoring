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
        "A sample of one process's .NET runtime: garbage collection counts, heap and working set, thread pool availability and queue length, lock contention, and the container limits it is running under. This is where a thread pool starvation or a memory problem is seen.")]
    [PrimaryKeyConstraint("PK_DotNetRuntimeMetric")]
    [TableIndex("IX_DotNetRuntimeMetric_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_DotNetRuntimeMetric_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"], Method = "gin")]
    public class DotNetRuntimeMetric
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? ProcessorCount { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? Gen0CollectionCount { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? Gen1CollectionCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? Gen2CollectionCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? TotalAllocatedBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(8)]
        public long? HeapSizeBytes { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? FragmentedBytes { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? MemoryLoadBytes { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(11)]
        public long? HighMemoryLoadThresholdBytes { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(12)]
        public long? WorkingSetBytes { get; set; }

        [Column(Order = 14)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(13)]
        public long? PrivateMemoryBytes { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? ThreadCount { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? ThreadPoolWorkerThreadsAvailable { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? ThreadPoolWorkerThreadsMax { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? ThreadPoolCompletionPortThreadsAvailable { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? ThreadPoolCompletionPortThreadsMax { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(19)]
        public long? ThreadPoolQueueLength { get; set; }

        [Column(Order = 21)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(20)]
        public long? CpuTimeMicroseconds { get; set; }

        [Column(Order = 22)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(21)]
        public long? RuntimeAvailableMemoryBytes { get; set; }

        [Column(Order = 23)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(22)]
        public long? RuntimeCommittedMemoryBytes { get; set; }

        [Column(Order = 24)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(23)]
        public double? ContainerCpuLimitCores { get; set; }

        [Column(Order = 25)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(24)]
        public long? ContainerCpuUsageMicroseconds { get; set; }

        [Column(Order = 26)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(25)]
        public long? ContainerCpuThrottledPeriods { get; set; }

        [Column(Order = 27)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(26)]
        public long? ContainerCpuThrottledMicroseconds { get; set; }

        [Column(Order = 28)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(27)]
        public long? ContainerMemoryLimitBytes { get; set; }

        [Column(Order = 29)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(28)]
        public long? ContainerMemoryUsageBytes { get; set; }

        [Column(Order = 30)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(29)]
        public long? GcPauseTimeMicroseconds { get; set; }

        [Column(Order = 31)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(30)]
        public long? LockContentionCount { get; set; }

        [Column(Order = 32)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "ThreadPool worker threads busy at the moment of the sample: ThreadPoolWorkerThreadsMax less ThreadPoolWorkerThreadsAvailable. Read beside ThreadPoolQueueLength to spot thread pool starvation.")]
        [Key(31)]
        public int? ThreadPoolWorkerThreadsBusy { get; set; }
    }
}