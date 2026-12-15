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
        "One tile on a dashboard: the SQL it runs, how its result is rendered, and where it sits in the grid. VisualisationTypeId says whether the display is a chart, a map or HTML.")]
    [PrimaryKeyConstraint("PK_VisualisationRegistryDatasource")]
    [ForeignKeyConstraint("FK_VisualisationRegistryDatasource_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [ForeignKeyConstraint("FK_VisualisationRegistryDatasource_VisualisationRegistryId_Visu",
        ["VisualisationRegistryId"], "VisualisationRegistry", ["Id"])]
    [TableIndex("IX_VisualisationRegistryDatasource_Guid", ["Guid"])]
    [TableIndex("IX_VisualisationRegistryDatasource_ImportId", ["ImportId"])]
    [TableIndex("IX_VisualisationRegistryDatasource_VisualisationRegistryId", ["VisualisationRegistryId"])]
    [TableIndex("UX_VisualisationRegistryDatasource_VisualisationRegistryId_Name",
        ["VisualisationRegistryId", "(lower(\"Name\"))"], Unique = true, Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class VisualisationRegistryDatasource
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
        public int? VisualisationRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(3)]
        public byte? Active { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(4)]
        public byte? Locked { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string UpdatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(9)]
        public byte? Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? InheritedId { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Version { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string Command { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public double? Priority { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(18)]
        public byte? IncludeGrid { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [Key(20)]
        public int? ColumnSpan { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? RowSpan { get; set; }

        [Association(ThisKey = "VisualisationRegistryId", OtherKey = "Id", CanBeNull = false)]
        [Key(22)]
        public VisualisationRegistry VisualisationRegistry { get; set; }

        [Column(Order = 23)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(23)]
        public Guid Guid { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [Key(24)]
        public int? ImportId { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Which chart the Datasource is drawn as, an enumeration id from DatasourceDisplayKind: 1=Column, 2=Bar, 3=StackedColumn, 4=StackedBar, 5=PercentStackedColumn, 6=PercentStackedBar, 7=Line, 8=Area, 9=StackedArea, 10=PercentStackedArea, 11=Pie, 12=Donut, 13=Scatter, 14=Histogram, 15=Heatmap, 16=Combo, 17=BoxPlot, 18=Candlestick, 19=Waterfall, 20=Funnel, 21=Radar, 22=Polar, 23=Gauge, 24=Bullet, 25=Sparkline, 26=Treemap, 27=Gantt, 28=Map, 29=Template. NULL or 0 means no chart is drawn and the Datasource is shown as a grid only. The chart is drawn on the server as an SVG from the columns of the Command, each column filling a chart role by position unless the RoleId of a series row says otherwise. Replaces the legacy VisualisationTypeId and VisualisationText, which held a Kendo JavaScript literal.")]
        [Key(26)]
        public int? DisplayKindId { get; set; }

        [Column(Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The template the Datasource is drawn from when DisplayKindId is 29 (Template): markup in a small Vue-style dialect, rendered on the server with every value escaped. NULL when unset or when the Datasource is drawn as another kind.")]
        [Key(27)]
        public string TemplateText { get; set; }

        [Column(Order = 27)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Visualisation Registry Datasource is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(28)]
        public string Description { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The 1-based dashboard grid column the tile starts in. NULL means the tile has not been placed and flows into the first free cell in Priority order, which is how every Datasource behaved before placement existed. Set when the dashboard is arranged on the canvas, and then the tile stays where it was put. On a screen too narrow for the grid the tiles are stacked by row, then column, then Priority.")]
        [Key(29)]
        public int? ColumnStart { get; set; }

        [Column(Order = 29)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The 1-based dashboard grid row the tile starts in. NULL means the tile has not been placed and flows into the first free cell in Priority order. Set together with ColumnStart when the dashboard is arranged on the canvas.")]
        [Key(30)]
        public int? RowStart { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How VisualisationText is rendered for this datasource. 1=Kendo chart built from the Javascript configuration in VisualisationText, 2=map Javascript, 3=HTML. Only validated when IncludeDisplay is set, so a datasource that feeds a grid rather than a display may hold 0.")]
        [IgnoreMember]
        public byte? VisualisationTypeId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string VisualisationText { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? IncludeDisplay { get; set; }
    }
}