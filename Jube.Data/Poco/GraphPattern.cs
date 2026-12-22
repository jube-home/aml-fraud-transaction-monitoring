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
        "A motif instance found by the pattern detectors over the money-flow events (fan-in, fan-out, gather-scatter, scatter-gather, temporal cycle, pass-through, smurfing, structuring window, dense block), with its members, parameters, score and the archive ids that are its evidence.")]
    [PrimaryKeyConstraint("GraphPattern_pkey")]
    [TableIndex("IX_GraphPattern_Identity", ["TenantRegistryId", "KindId", "AnchorNodeId", "WindowFrom"],
        Unique = true)]
    [TableIndex("IX_GraphPattern_Tenant_State", ["TenantRegistryId", "StateId", "LastDetectedDate DESC"])]
    public class GraphPattern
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
        [ColumnType("integer")]
        [NotNull]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "As GraphPatternKind: 1 FanOut, 2 FanIn, 3 GatherScatter, 4 ScatterGather, 5 TemporalCycle, 6 PassThrough, 7 SmurfTypeOne, 8 SmurfTypeTwo, 9 StructuringWindow, 10 DenseBlock.")]
        [Key(2)]
        public byte KindId { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The node the instance is anchored on, matching GraphNode.Id.")]
        [Key(3)]
        public long AnchorNodeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Detector score; its meaning depends on the kind and is stated in Parameters.")]
        [Key(4)]
        public double Score { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("Start of the period the instance covers (UTC).")]
        [Key(5)]
        public DateTime WindowFrom { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("End of the period the instance covers (UTC).")]
        [Key(6)]
        public DateTime WindowTo { get; set; }

        [Column(Order = 8)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment("Detector parameters and measured values as JSON.")]
        [DataType(DataType.BinaryJson)]
        [Key(7)]
        public string Parameters { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint[]")]
        [Nullable]
        [ColumnComment("Archive ids of the transactions that form the instance.")]
        [Key(8)]
        public long[] ArchiveIds { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of nodes in the instance.")]
        [Key(9)]
        public int MemberCount { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The case opened from the pattern, when one was.")]
        [Key(10)]
        public int? CaseId { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("As GraphPatternState: 1 New, 2 Seen, 3 Dismissed, 4 Cased.")]
        [Key(11)]
        public byte StateId { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When a detector first found the instance (UTC).")]
        [Key(12)]
        public DateTime FirstDetectedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When a detector last found the instance (UTC).")]
        [Key(13)]
        public DateTime LastDetectedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user who last marked the instance seen, dismissed or cased. Null while it is new.")]
        [Key(14)]
        public string DecidedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When that decision was made (UTC). Null while it is new.")]
        [Key(15)]
        public DateTime? DecidedDate { get; set; }
    }
}