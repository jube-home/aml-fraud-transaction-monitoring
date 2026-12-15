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
        "A named, typed column a template tile is expected to return and the chart role it takes, copied into VisualisationRegistryDatasourceSeries. Global, written only when the database is migrated. Has no Guid because the table it is copied into has none.")]
    [PrimaryKeyConstraint("PK_DefaultVisualisationRegistryDatasourceSeries")]
    [ForeignKeyConstraint("FK_DefaultVisualisationRegistryDatasourceSeries_DefaultVisualis",
        ["DefaultVisualisationRegistryDatasourceId"], "DefaultVisualisationRegistryDatasource", ["Id"])]
    [TableIndex("IX_DefaultVisualisationRegistryDatasourceSeries_DatasourceId",
        ["DefaultVisualisationRegistryDatasourceId"])]
    public class DefaultVisualisationRegistryDatasourceSeries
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
        [ColumnComment("The template tile the column belongs to.")]
        [Key(1)]
        public int DefaultVisualisationRegistryDatasourceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The column name, which is the alias in the SELECT list of the tile. Never localised.")]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The data type of the column. See VisualisationRegistryDatasourceSeries.DataTypeId.")]
        [Key(3)]
        public int DataTypeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("Position of the column in the SELECT list, counting from 1.")]
        [Key(4)]
        public int Ordinal { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The chart role the column is explicitly assigned to, or null. See VisualisationRegistryDatasourceSeries.RoleId.")]
        [Key(5)]
        public int? RoleId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Order among the columns of the same role, or null when RoleId is null.")]
        [Key(6)]
        public int? RoleOrder { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(7)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("0 while the template is shipped, 1 once it has been withdrawn.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the template was withdrawn, in UTC.")]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the template.")]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 when the column is left out of the grid of the template tile, NULL or 0 when it is shown. Copied into VisualisationRegistryDatasourceSeries.GridHidden; see that column.")]
        [Key(12)]
        public byte? GridHidden { get; set; }
    }
}