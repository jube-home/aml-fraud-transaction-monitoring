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
        "One fact about a case used to find similar cases in the same case workflow. The set of rows for a case is its similarity vector. Rebuilt by the similarity sweep while the case is open and left as it stood once the case is closed. Informational only: nothing here affects ranking.")]
    [PrimaryKeyConstraint("PK_CaseSimilarityComponent")]
    [TableIndex("IX_CaseSimilarityComponent_Case", ["CaseId", "KindId", "Component"], Unique = true)]
    [TableIndex("IX_CaseSimilarityComponent_Lookup", ["CaseWorkflowGuid", "KindId", "Component"], Include = ["CaseId"],
        Predicate = "\"Deleted\" = 0")]
    public class CaseSimilarityComponent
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
        [ColumnComment("The case the fact describes.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The case workflow the case belongs to. Cases are only compared within one workflow.")]
        [Key(2)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (CaseSimilarityKind), the kind of fact: 1 Rule, 2 Model, 3 Tag, 4 Entity, 5 Category, 6 Measure, 7 Feature, 8 Band.")]
        [Key(3)]
        public short KindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(300)")]
        [NotNull]
        [ColumnComment(
            "The fact itself. Rule, model and tag names are stored as they are. Entity and Category facts are the field name and a keyed hash of the value, never the value. Measure, Feature and Band facts are a name and a size band.")]
        [Key(4)]
        public string Component { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(5)]
        public byte Deleted { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(6)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(7)]
        public string DeletedUser { get; set; }
    }
}