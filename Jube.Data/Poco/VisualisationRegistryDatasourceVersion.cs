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
        "Audit history for VisualisationRegistryDatasource. On update the superseded VisualisationRegistryDatasource row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryDatasourceId points back at the live row. See VisualisationRegistryDatasource for what the columns mean.")]
    [PrimaryKeyConstraint("PK_VisualisationRegistryDatasourceVersion")]
    [ForeignKeyConstraint("FK_VisualisationRegistryDatasourceVersion_VisualisationRegistry",
        ["VisualisationRegistryDatasourceId"], "VisualisationRegistryDatasource", ["Id"])]
    public class VisualisationRegistryDatasourceVersion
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
        public int? VisualisationRegistryDatasourceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? VisualisationRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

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

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? InheritedId { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? Version { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string Command { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public double? Priority { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(19)]
        public byte? IncludeGrid { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? ColumnSpan { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? RowSpan { get; set; }

        [Column(Order = 24)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(23)]
        public Guid Guid { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The DisplayKindId the Datasource held at this version. See the same column on VisualisationRegistryDatasource.")]
        [Key(24)]
        public int? DisplayKindId { get; set; }

        [Column(Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The TemplateText the Datasource held at this version. See the same column on VisualisationRegistryDatasource.")]
        [Key(25)]
        public string TemplateText { get; set; }

        [Column(Order = 27)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Visualisation Registry Datasource carried at the moment this superseded version was copied out of the live row in VisualisationRegistryDatasource.")]
        [Key(26)]
        public string Description { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The ColumnStart the Datasource held at this version. See the same column on VisualisationRegistryDatasource.")]
        [Key(27)]
        public int? ColumnStart { get; set; }

        [Column(Order = 29)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The RowStart the Datasource held at this version. See the same column on VisualisationRegistryDatasource.")]
        [Key(28)]
        public int? RowStart { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How VisualisationText is rendered for this datasource. 1=Kendo chart built from the Javascript configuration in VisualisationText, 2=map Javascript, 3=HTML. Only validated when IncludeDisplay is set, so a datasource that feeds a grid rather than a display may hold 0.")]
        [IgnoreMember]
        public byte? VisualisationTypeId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 18)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string VisualisationText { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? IncludeDisplay { get; set; }
    }
}