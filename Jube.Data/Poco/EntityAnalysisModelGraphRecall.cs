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
        "An entity a model recalls from the graph at invocation: the payload field whose value names a graph node, read as a typed object under Graph.{Name} in rules (distances to confirmed cases and to tags, hub flag, degrees, community rate, centralities, pattern membership and, against a named counterpart entity, the edge facts). The HTTP Adaptation twin for the network graph.")]
    [PrimaryKeyConstraint("EntityAnalysisModelGraphRecall_pkey")]
    [ForeignKeyConstraint("EntityAnalysisModelGraphRecall_EntityAnalysisModelId_fkey", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelGraphRecall_Model", ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelGraphRecall_Name", ["EntityAnalysisModelId", "(lower(\"Name\"))"], Unique = true,
        Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class EntityAnalysisModelGraphRecall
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The model the graph recall belongs to, matching EntityAnalysisModel.Id.")]
        [Key(1)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The entity name used in rules as Graph.{Name}; unique within the model, identifier-safe.")]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The model request XPath (flagged Report Table) whose value identifies the entity.")]
        [Key(3)]
        public string RequestXPathName { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The graph node key the value is filed under when it differs from the field name, as GraphRegistryEdge.ToNodeKey; null means the field name.")]
        [Key(4)]
        public string NodeKey { get; set; }

        [Column(Order = 6)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The Graph Registry whose edge definitions scope the edge facts against the counterpart; null uses every active definition of the tenant.")]
        [Key(5)]
        public Guid? GraphRegistryGuid { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The name of another entity of the same model this one is paired with for edge facts and bridge detection; joins are explicit, never guessed.")]
        [Key(6)]
        public string CounterpartName { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("When 1 the entity object is returned in the response JSON under Graph.")]
        [Key(7)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("When 1 the entity object is written into the archive JSON for reporting and training.")]
        [Key(8)]
        public byte? ReportTable { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(9)]
        public byte? Active { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(10)]
        public byte? Locked { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Version { get; set; }

        [Column(Order = 13)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnDefault("gen_random_uuid()")]
        [Key(12)]
        public Guid Guid { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string CreatedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string UpdatedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(17)]
        public byte? Deleted { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(18)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public string DeletedUser { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(20)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [IgnoreMember]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Graph Recall is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(21)]
        public string Description { get; set; }
    }
}