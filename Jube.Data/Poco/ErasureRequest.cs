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
        "A governed request to erase everything held about one subject, identified by an archive key name and value. A second person approves it, and the engine then removes the archived transactions, their keys, tags and versions, the subject's graph nodes and edges, and nulls the payload copy on closed cases. The row is kept as the record of the erasure with its counts, and holds no personal data other than the key value itself.")]
    [PrimaryKeyConstraint("PK_ErasureRequest")]
    [TableIndex("IX_ErasureRequest_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_ErasureRequest_State", ["TenantRegistryId", "StateId"])]
    public class ErasureRequest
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
        [ColumnType("uuid")]
        [NotNull]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the subject belongs to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The archive key name the subject is identified by, for example AccountId.")]
        [Key(3)]
        public string KeyName { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The key value of the subject, exactly as archived.")]
        [Key(4)]
        public string KeyValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(1000)")]
        [NotNull]
        [ColumnComment("Why the erasure was requested, for example the data subject request reference.")]
        [Key(5)]
        public string Reason { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ErasureState): 1 Pending approval, 2 Approved and waiting for the engine, 3 Executed, 4 Rejected, 5 Retracted, 6 Refused.")]
        [Key(6)]
        public short StateId { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (ErasureRefusalReason): 1 Legal hold, 2 Open case, 3 Inside the retention minimum, 4 Nothing found. Set when the state is Refused.")]
        [Key(7)]
        public short? RefusalReasonId { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many archived transactions matched the subject when the request was made or executed.")]
        [Key(8)]
        public int? ArchiveRowsFound { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many archived transactions were removed.")]
        [Key(9)]
        public int? ArchiveRowsRemoved { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many graph nodes for the subject were removed.")]
        [Key(10)]
        public int? GraphNodesRemoved { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many graph edges touching those nodes were removed.")]
        [Key(11)]
        public int? GraphEdgesRemoved { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many closed cases had their copy of the payload cleared. The cases themselves are kept.")]
        [Key(12)]
        public int? CasePayloadsNulled { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("Who asked. Never the approver.")]
        [Key(13)]
        public string RequestedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When it was asked.")]
        [Key(14)]
        public DateTime RequestedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Who approved, rejected or retracted it.")]
        [Key(15)]
        public string DecidedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When it was decided.")]
        [Key(16)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment("The reason given with the decision.")]
        [Key(17)]
        public string DecisionNote { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the engine executed or refused it.")]
        [Key(18)]
        public DateTime? ExecutedDate { get; set; }
    }
}