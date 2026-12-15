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
        "A sample of one container's state and resource use at a point in time, for the infrastructure observability pages.")]
    [PrimaryKeyConstraint("PK_DockerContainerMetric")]
    [TableIndex("IX_DockerContainerMetric_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_DockerContainerMetric_Image_Trgm", ["(lower(\"Image\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_DockerContainerMetric_Name_Trgm", ["(lower(\"Name\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_DockerContainerMetric_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_DockerContainerMetric_State_Trgm", ["(lower(\"State\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_DockerContainerMetric_Status_Trgm", ["(lower(\"Status\")) gin_trgm_ops"], Method = "gin")]
    public class DockerContainerMetric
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
        public DateTime? OccurredDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(2)]
        public string ContainerId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string Image { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(5)]
        public string State { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(6)]
        public string Status { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? RestartCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(8)]
        public bool? OomKilled { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? ExitCode { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? StartedAt { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(11)]
        public string HealthStatus { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(12)]
        public double? CpuUsagePercent { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? OnlineCpus { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(14)]
        public long? MemoryUsageBytes { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(15)]
        public long? MemoryLimitBytes { get; set; }

        [Column(Order = 17)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(16)]
        public double? MemoryPercent { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public long? NetworkRxBytes { get; set; }

        [Column(Order = 19)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(18)]
        public long? NetworkTxBytes { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(19)]
        public long? BlockReadBytes { get; set; }

        [Column(Order = 21)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(20)]
        public long? BlockWriteBytes { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? PidsCurrent { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? PidsLimit { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(23)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(24)]
        public string Instance { get; set; }
    }
}