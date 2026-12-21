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
        "The headline throughput counters for one model on one instance per sampling period: invocations, gateway matches, elevations and the limits that were hit, the implicit asynchronous outcomes, and the fastest and slowest response. This is the table a throughput or latency question should start from.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelProcessingCounter")]
    [TableIndex("IX_EntityAnalysisModelProcessingCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_EntityAnalysisModelProcessingCounter_EntityAnalysisModelGuid", ["EntityAnalysisModelGuid"])]
    public class EntityAnalysisModelProcessingCounter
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
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? ModelInvoke { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? GatewayMatch { get; set; }

        [Column(Order = 12)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(5)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? ResponseElevation { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? ResponseElevationSum { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public double? ActivationWatcher { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? ResponseElevationValueLimit { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? ResponseElevationLimit { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? ResponseElevationValueGatewayLimit { get; set; }

        [Association(ThisKey = "EntityAnalysisModelGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(12)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(13)]
        public long ModelTotalResponseTime { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? ImplicitAsyncInvoke { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? ImplicitAsyncTimeout { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? ImplicitAsyncCompletedAfterTimeout { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? ImplicitAsyncFaultedAfterTimeout { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(18)]
        public long? MinResponseTimeMicroseconds { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(19)]
        public long? MaxResponseTimeMicroseconds { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(20)]
        public int? ArchiveWalPendingCount { get; set; }
    }
}