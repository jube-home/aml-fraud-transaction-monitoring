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
    [TableComment("Version history of EntityAnalysisModelSvirfd, one row per saved change.")]
    [PrimaryKeyConstraint("EntityAnalysisModelSvirfdVersion_pkey")]
    [TableIndex("IX_EntityAnalysisModelSvirfdVersion_Parent", ["EntityAnalysisModelSvirfdId"])]
    public class EntityAnalysisModelSvirfdVersion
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
        [ColumnComment("The row this earlier state belongs to, matching EntityAnalysisModelSvirfd.Id.")]
        [Key(1)]
        public int? EntityAnalysisModelSvirfdId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The model the Svirfd entry belongs to, matching EntityAnalysisModel.Id.")]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The entry name used in rules as Svirfd.{Name}.{Member}; unique within the model, identifier-safe.")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The model request XPath of data type IP (8) whose value is the address looked up.")]
        [Key(4)]
        public string RequestXPathName { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("When 1 the whole IP intelligence record is returned in the response JSON under Svirfd.")]
        [Key(5)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "When 1 the record is written into the archive JSON under svirfd, which reporting, training and the case journal drift comparison read.")]
        [Key(6)]
        public byte? ReportTable { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(7)]
        public byte? Active { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(8)]
        public byte? Locked { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? Version { get; set; }

        [Column(Order = 11)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(10)]
        public Guid Guid { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string UpdatedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public byte? Deleted { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string DeletedUser { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "When 1 the plain-English narrative is rendered onto the record at invocation, so it is returned in the response and archived with it.")]
        [Key(18)]
        public byte? Narrative { get; set; }

        [Column(Order = 20)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Svirfd carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelSvirfd.")]
        [Key(19)]
        public string Description { get; set; }
    }
}