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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One backtest of a rule against archived data, claimed by a server and heartbeating while it works, recording how much was scanned and evaluated and what the result was.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelBacktestInstance")]
    [TableIndex("IX_EntityAnalysisModelBacktestInstance_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_EntityAnalysisModelBacktestInstance_Status_CreatedDate", ["Status", "CreatedDate"])]
    [TableIndex("IX_EntityAnalysisModelBacktestInstance_TenantRegistryId_EntityA",
        ["TenantRegistryId", "EntityAnalysisModelId", "RuleType", "RuleId"])]
    public class EntityAnalysisModelBacktestInstance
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
        [NotNull]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [Key(3)]
        public int EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [Key(4)]
        public string RuleType { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? RuleId { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [NotNull]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string Request { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [Key(7)]
        public short Status { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(8)]
        public long Scanned { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(9)]
        public long Evaluated { get; set; }

        [Column(Order = 11)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(10)]
        public double Progress { get; set; }

        [Column(Order = 12)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(11)]
        public string Result { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string Error { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(13)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string CreatedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string ClaimedBy { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? ClaimedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(20)]
        public short Deleted { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(21)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string DeletedUser { get; set; }
    }
}