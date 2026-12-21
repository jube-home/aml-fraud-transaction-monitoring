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
        "An IP address field of a model that is looked up for IP intelligence (svirfd.com) at invocation: geolocation with its evidence and confidence, ASN and routing with RPKI, VPN, Tor and relay lists, cloud and connection type. The whole record is read as a typed object under Svirfd.{Name}.{Member} in every rule type, returned in the response when ResponsePayload is 1 and archived for the case journal when ReportTable is 1. The HTTP Adaptation twin for IP intelligence.")]
    [PrimaryKeyConstraint("EntityAnalysisModelSvirfd_pkey")]
    [ForeignKeyConstraint("EntityAnalysisModelSvirfd_EntityAnalysisModelId_fkey", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelSvirfd_Model", ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelSvirfd_Name", ["EntityAnalysisModelId", "(lower(\"Name\"))"], Unique = true,
        Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class EntityAnalysisModelSvirfd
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
        [ColumnComment("The model the Svirfd entry belongs to, matching EntityAnalysisModel.Id.")]
        [Key(1)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The entry name used in rules as Svirfd.{Name}.{Member}; unique within the model, identifier-safe.")]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The model request XPath of data type IP (8) whose value is the address looked up.")]
        [Key(3)]
        public string RequestXPathName { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("When 1 the whole IP intelligence record is returned in the response JSON under Svirfd.")]
        [Key(4)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "When 1 the record is written into the archive JSON under svirfd, which reporting, training and the case journal drift comparison read.")]
        [Key(5)]
        public byte? ReportTable { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(6)]
        public byte? Active { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(7)]
        public byte? Locked { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? Version { get; set; }

        [Column(Order = 10)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnDefault("gen_random_uuid()")]
        [Key(9)]
        public Guid Guid { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string UpdatedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(14)]
        public byte? Deleted { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string DeletedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(17)]
        public int? ImportId { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "When 1 the plain-English narrative is rendered onto the record at invocation, so it is returned in the response and archived with it.")]
        [Key(18)]
        public byte? Narrative { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [IgnoreMember]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 20)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Svirfd is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(19)]
        public string Description { get; set; }
    }
}