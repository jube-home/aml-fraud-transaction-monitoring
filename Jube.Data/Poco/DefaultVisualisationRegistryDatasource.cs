/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
        "One tile of a template dashboard: the SQL it runs, how its result is drawn and where it sits in the grid, copied into VisualisationRegistryDatasource with the dashboard. Global, written only when the database is migrated.")]
    [PrimaryKeyConstraint("PK_DefaultVisualisationRegistryDatasource")]
    [ForeignKeyConstraint("FK_DefaultVisualisationRegistryDatasource_DefaultVisualisationR",
        ["DefaultVisualisationRegistryId"], "DefaultVisualisationRegistry", ["Id"])]
    [TableIndex("IX_DefaultVisualisationRegistryDatasource_RegistryId", ["DefaultVisualisationRegistryId"])]
    [TableIndex("UX_DefaultVisualisationRegistryDatasource_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_DefaultVisualisationRegistryDatasource_Key", ["Key"], Unique = true)]
    public class DefaultVisualisationRegistryDatasource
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The stable identity of the template, the same on every install.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The template dashboard the tile belongs to.")]
        [Key(2)]
        public int DefaultVisualisationRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "A readable dotted path that begins with the Key of the template dashboard, such as Cases.Registers.OpenCasesByStatus.")]
        [Key(3)]
        public string Key { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The English name of the tile the copy takes when no localised name applies. Unique within its dashboard.")]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The English description of what the tile shows. Up to 500 characters.")]
        [Key(5)]
        public string Description { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The SQL the tile runs. It reads only fixed platform tables and the engine written sections of the archived transaction, never the payload fields or configuration of a model.")]
        [Key(6)]
        public string Command { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "The order of the tile on the dashboard when it has not been placed. See VisualisationRegistryDatasource.Priority.")]
        [Key(7)]
        public int Priority { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the result is also shown as a grid, 0 when only as the chart.")]
        [Key(8)]
        public short IncludeGrid { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("How many grid columns the tile spans.")]
        [Key(9)]
        public int ColumnSpan { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("How many grid rows the tile spans.")]
        [Key(10)]
        public int RowSpan { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The 1-based grid column the tile starts in, or null when it flows into the first free cell.")]
        [Key(11)]
        public int? ColumnStart { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The 1-based grid row the tile starts in, or null when it flows into the first free cell.")]
        [Key(12)]
        public int? RowStart { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Which chart the tile is drawn as. See VisualisationRegistryDatasource.DisplayKindId.")]
        [Key(13)]
        public int? DisplayKindId { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The template the tile is drawn from when DisplayKindId is 29. Text inside it is English and is not localised.")]
        [Key(14)]
        public string TemplateText { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(15)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(16)]
        public string CreatedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("0 while the template is shipped, 1 once it has been withdrawn.")]
        [Key(17)]
        public byte Deleted { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the template was withdrawn, in UTC.")]
        [Key(18)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the template.")]
        [Key(19)]
        public string DeletedUser { get; set; }
    }
}