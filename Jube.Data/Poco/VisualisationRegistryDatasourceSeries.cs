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
        "A named, typed series a dashboard tile's query is expected to return, which is what the chart binds to.")]
    [PrimaryKeyConstraint("PK_VisualisationRegistryDatasourceSeries")]
    [ForeignKeyConstraint("FK_VisualisationRegistryDatasourceSeries_VisualisationRegistryD",
        ["VisualisationRegistryDatasourceId"], "VisualisationRegistryDatasource", ["Id"])]
    [TableIndex("IX_VisualisationRegistryDatasourceSeries_VisualisationRegistryD",
        ["VisualisationRegistryDatasourceId"])]
    public class VisualisationRegistryDatasourceSeries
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
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int DataTypeId { get; set; }

        [Association(ThisKey = "VisualisationRegistryDatasourceId", OtherKey = "Id",
            CanBeNull = true)]
        [Key(4)]
        public VisualisationRegistryDatasource VisualisationRegistryDatasource { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Position of the column in the SELECT list of the Datasource Command, counting from 1. Charts take their series from the columns in this order. Rebuilt every time the Datasource is saved. Rows written before this column existed were numbered by Id.")]
        [Key(5)]
        public int Ordinal { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The chart role this column has been explicitly assigned to, an enumeration id from DatasourceChartRole: 1=Category, 2=Value, 3=Series, 4=X, 5=Y, 6=Size, 7=Open, 8=High, 9=Low, 10=Close, 11=Minimum, 12=FirstQuartile, 13=Median, 14=ThirdQuartile, 15=Maximum, 16=Latitude, 17=Longitude, 18=Country, 19=Label, 20=Parent, 21=Start, 22=End, 23=Target, 24=Row, 25=Column, 26=Line, 27=SecondaryLine. NULL means the column has no explicit role: when the chart is drawn it is assigned a role by position, so most columns of most Datasources are NULL. A column holds at most one role.")]
        [Key(6)]
        public int? RoleId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Order among the columns assigned to the same RoleId, counting from 1, for roles that take several columns such as Value, where each column is drawn as its own series. NULL when RoleId is NULL.")]
        [Key(7)]
        public int? RoleOrder { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(8)]
        public byte Deleted { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this column is left out of the grid of the Datasource: NULL or 0 shown, 1 hidden. Set per column by the In grid switch of the Datasource builder and rebuilt with the other series rows every time the Datasource is saved. A hidden column is still returned by the Command and still drawn by the chart; it is only left out of the grid, on the server, so its values never reach the browser in the grid. The grid shows its columns in the order of the SELECT list, never in an order of its own. Has no effect when IncludeGrid on VisualisationRegistryDatasource is off.")]
        [Key(11)]
        public byte? GridHidden { get; set; }
    }
}