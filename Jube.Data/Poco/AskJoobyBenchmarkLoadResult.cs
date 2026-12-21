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
        "One concurrency level of a load sweep: how long requests of one size took and how much the endpoint produced while that many were in flight.")]
    [PrimaryKeyConstraint("PK_AskJoobyBenchmarkLoadResult")]
    [ForeignKeyConstraint("FK_AskJoobyBenchmarkLoadResult_AskJoobyBenchmarkInstance", ["AskJoobyBenchmarkInstanceId"],
        "AskJoobyBenchmarkInstance", ["Id"])]
    [TableIndex("IX_AskJoobyBenchmarkLoadResult_InstanceId_Concurrency", ["AskJoobyBenchmarkInstanceId", "Concurrency"])]
    public class AskJoobyBenchmarkLoadResult
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The run, matching AskJoobyBenchmarkInstance.Id.")]
        [Key(1)]
        public long AskJoobyBenchmarkInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("The number of requests held in flight at once for this level.")]
        [Key(2)]
        public short Concurrency { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The requests sent at this level.")]
        [Key(3)]
        public int Requests { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The requests that failed or timed out. They are left out of every timing.")]
        [Key(4)]
        public int Errored { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The median time from sending a request to the first token of the reply, in milliseconds.")]
        [Key(5)]
        public long FirstTokenP50Ms { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The 95th percentile time to the first token, in milliseconds.")]
        [Key(6)]
        public long FirstTokenP95Ms { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The median time from sending a request to the end of the reply, in milliseconds.")]
        [Key(7)]
        public long DurationP50Ms { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The 95th percentile time to the end of the reply, in milliseconds.")]
        [Key(8)]
        public long DurationP95Ms { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Output tokens of every request of the level divided by the wall time of the level.")]
        [Key(9)]
        public double OutputTokensPerSecond { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The input tokens the endpoint reported for the level.")]
        [Key(10)]
        public long InputTokens { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The output tokens the endpoint reported for the level.")]
        [Key(11)]
        public long OutputTokens { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The wall time of the level, in milliseconds.")]
        [Key(12)]
        public long DurationMs { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the level finished.")]
        [Key(13)]
        public DateTime CreatedDate { get; set; }
    }
}
