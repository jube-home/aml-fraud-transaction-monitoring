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
        "One background pass over a search key for a model, counting its distinct values and expiring stale cache, which is the work that keeps abstraction rules answerable without scanning the archive.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelSearchKeyCalculationInstance")]
    [TableIndex("IX_EntityAnalysisModelSearchKeyCalculationInstance_EntityAnalys", ["EntityAnalysisModelGuid"])]
    public class EntityAnalysisModelSearchKeyCalculationInstance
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
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.")]
        [Key(1)]
        public string SearchKey { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(3)]
        public byte? Completed { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(5)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? DistinctValuesCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? DistinctValuesUpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? DistinctValuesProcessedValuesCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? DistinctValuesProcessedValuesUpdatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? DistinctFetchToDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? ExpiredSearchKeyCacheDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? ExpiredSearchKeyCacheCount { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? Priority { get; set; }

        [Association(ThisKey = "EntityAnalysisModelGuid", OtherKey = "Guid", CanBeNull = false)]
        [Key(13)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }
    }
}