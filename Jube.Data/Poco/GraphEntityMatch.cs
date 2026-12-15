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
        "A candidate that two graph nodes are the same real-world entity, with the evidence for it. An analyst confirms or rejects it; confirmed matches are merged into one resolved entity by setting GraphNode.ResolvedEntityId, and undoing a decision takes the merge away again. Nothing is ever merged without a confirmation unless auto-confirm of hard identifiers is switched on.")]
    [PrimaryKeyConstraint("PK_GraphEntityMatch")]
    [TableIndex("IX_GraphEntityMatch_Pair", ["TenantRegistryId", "NodeIdA", "NodeIdB"], Unique = true)]
    [TableIndex("IX_GraphEntityMatch_Queue", ["TenantRegistryId", "DecisionId", "Posterior DESC"])]
    public class GraphEntityMatch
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
        [ColumnComment("The tenant both nodes belong to.")]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The lower of the two node ids. Joins GraphNode on Id.")]
        [Key(2)]
        public long NodeIdA { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The higher of the two node ids. Joins GraphNode on Id.")]
        [Key(3)]
        public long NodeIdB { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (GraphEntityMatchSource): 1 shared hard identifier, 2 fuzzy comparison of values.")]
        [Key(4)]
        public short SourceId { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment(
            "Estimated probability the nodes are the same entity, from the Fellegi-Sunter weights; a shared hard identifier is near certain. Evidence, not a decision.")]
        [Key(5)]
        public double Posterior { get; set; }

        [Column(DataType = LinqToDB.DataType.BinaryJson, Order = 7)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "JSON: what agreed and how much it weighed, for example the shared identifier and how many records share it, or the folded values, the similarity and the weights.")]
        [Key(6)]
        public string Evidence { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (GraphEntityMatchDecision): 1 Pending, 2 Confirmed, 3 Rejected.")]
        [Key(7)]
        public short DecisionId { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Who confirmed or rejected it, or System when auto-confirmed.")]
        [Key(8)]
        public string DecidedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When it was decided.")]
        [Key(9)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("Optional reason given with the decision.")]
        [Key(10)]
        public string DecisionNote { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(11)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "For a confirmed match, the id of the resolved entity both nodes now belong to (the lowest node id in the merged group); empty otherwise.")]
        [Key(12)]
        public long? ResolvedEntityId { get; set; }
    }
}