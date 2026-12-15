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
        "Audit history for VisualisationRegistry. On update the superseded VisualisationRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryId points back at the live row. See VisualisationRegistry for what the columns mean.")]
    [PrimaryKeyConstraint("PK_VisualisationRegistryVersion")]
    [ForeignKeyConstraint("FK_VisualisationRegistryVersion_VisualisationRegistryId_Visuali",
        ["VisualisationRegistryId"], "VisualisationRegistry", ["Id"])]
    [TableIndex("IX_VisualisationRegistryVersion_VisualisationRegistryId", ["VisualisationRegistryId"])]
    public class VisualisationRegistryVersion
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
        [Nullable]
        [Key(1)]
        public int VisualisationRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string CreatedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(4)]
        public byte? Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(5)]
        public byte? Locked { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(8)]
        public byte? Deleted { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string UpdatedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Columns { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? ColumnWidth { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? RowHeight { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? Version { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The value of ContextKindId at the time the version was recorded.")]
        [Key(17)]
        public byte? ContextKindId { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Visualisation Registry carried at the moment this superseded version was copied out of the live row in VisualisationRegistry.")]
        [Key(18)]
        public string Description { get; set; }

        [Column(Order = 22)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The DefaultTemplateGuid the Visualisation Registry carried at the moment this superseded version was copied out of the live row in VisualisationRegistry.")]
        [Key(19)]
        public Guid? DefaultTemplateGuid { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [IgnoreMember]
        public int? TenantRegistryId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 19)]
        [ColumnType("uuid")]
        [Nullable]
        [IgnoreMember]
        public Guid? Guid { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? ShowInDirectory { get; set; }
    }
}