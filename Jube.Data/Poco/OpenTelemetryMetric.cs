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
        "Metrics received over OpenTelemetry, one row per instrument and tag set per sampling period, with count, sum, minimum and maximum.")]
    [PrimaryKeyConstraint("PK_OpenTelemetryMetric")]
    [TableIndex("IX_OpenTelemetryMetric_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_OpenTelemetryMetric_MetricName_Trgm", ["(lower(\"MetricName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_OpenTelemetryMetric_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_OpenTelemetryMetric_Tags_Trgm", ["(lower(\"Tags\")) gin_trgm_ops"], Method = "gin")]
    public class OpenTelemetryMetric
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
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string MetricName { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(3)]
        public string InstrumentType { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(4)]
        public string Tags { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? Count { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(6)]
        public double? Sum { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? Min { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? Max { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(10)]
        public string Instance { get; set; }
    }
}