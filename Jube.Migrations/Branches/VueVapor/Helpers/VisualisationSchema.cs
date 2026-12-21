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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class VisualisationSchema
    {
        public static void AlterTables(Migration migration)
        {
            AlterVisualisationRegistry(migration);
            AlterVisualisationRegistryDatasource(migration);
            AlterVisualisationRegistryDatasourceSeries(migration);
            AlterVisualisationRegistryDatasourceVersion(migration);
            AlterVisualisationRegistryParameter(migration);
            AlterVisualisationRegistryParameterVersion(migration);
            AlterVisualisationRegistryVersion(migration);
        }

        private static void AlterVisualisationRegistry(Migration migration)
        {
            migration.Alter.Table("VisualisationRegistry")
                .AddColumn("ContextKindId").AsInt16().Nullable().WithDefaultValue(1)
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("DefaultTemplateGuid").AsGuid().Nullable();

            SchemaComment.OnColumn(migration, "VisualisationRegistry", "ContextKindId",
                "Where the visualisation is shown: 1 Directory, listed and recalled by the roles it is granted to, 2 Case, embedded as the dashboard of a Case. It replaces the former Show In Directory flag: a registry that was shown in the Directory is 1 and one that was not is 2. A registry shown in a Case receives the built-in SQL parameter @Id, the id of the Case, from which anything else is traced in the SQL.");
            SchemaComment.OnColumn(migration, "VisualisationRegistry", "Description",
                "Optional free text the user enters to describe what this Visualisation Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "VisualisationRegistry", "DefaultTemplateGuid",
                "The Guid of the DefaultVisualisationRegistry template this dashboard was copied from when the default dashboards were provisioned or reset. Non-null means the dashboard is a default of the platform; NULL means a person created it, or it is a default the person edited and a reset kept as their own. Never changed by editing the dashboard and never shown in the form.");
        }

        private static void AlterVisualisationRegistryDatasource(Migration migration)
        {
            migration.Alter.Table("VisualisationRegistryDatasource")
                .AddColumn("DisplayKindId").AsInt32().Nullable()
                .AddColumn("TemplateText").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("ColumnStart").AsInt32().Nullable()
                .AddColumn("RowStart").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasource", "DisplayKindId",
                "Which chart the Datasource is drawn as, an enumeration id from DatasourceDisplayKind: 1=Column, 2=Bar, 3=StackedColumn, 4=StackedBar, 5=PercentStackedColumn, 6=PercentStackedBar, 7=Line, 8=Area, 9=StackedArea, 10=PercentStackedArea, 11=Pie, 12=Donut, 13=Scatter, 14=Histogram, 15=Heatmap, 16=Combo, 17=BoxPlot, 18=Candlestick, 19=Waterfall, 20=Funnel, 21=Radar, 22=Polar, 23=Gauge, 24=Bullet, 25=Sparkline, 26=Treemap, 27=Gantt, 28=Map, 29=Template. NULL or 0 means no chart is drawn and the Datasource is shown as a grid only. The chart is drawn on the server as an SVG from the columns of the Command, each column filling a chart role by position unless the RoleId of a series row says otherwise. Replaces the legacy VisualisationTypeId and VisualisationText, which held a Kendo JavaScript literal.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasource", "TemplateText",
                "The template the Datasource is drawn from when DisplayKindId is 29 (Template): markup in a small Vue-style dialect, rendered on the server with every value escaped. NULL when unset or when the Datasource is drawn as another kind.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasource", "Description",
                "Optional free text the user enters to describe what this Visualisation Registry Datasource is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasource", "ColumnStart",
                "The 1-based dashboard grid column the tile starts in. NULL means the tile has not been placed and flows into the first free cell in Priority order, which is how every Datasource behaved before placement existed. Set when the dashboard is arranged on the canvas, and then the tile stays where it was put. On a screen too narrow for the grid the tiles are stacked by row, then column, then Priority.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasource", "RowStart",
                "The 1-based dashboard grid row the tile starts in. NULL means the tile has not been placed and flows into the first free cell in Priority order. Set together with ColumnStart when the dashboard is arranged on the canvas.");
        }

        private static void AlterVisualisationRegistryDatasourceSeries(Migration migration)
        {
            migration.Alter.Table("VisualisationRegistryDatasourceSeries")
                .AddColumn("Ordinal").AsInt32().NotNullable().WithDefaultValue(0)
                .AddColumn("RoleId").AsInt32().Nullable()
                .AddColumn("RoleOrder").AsInt32().Nullable()
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable()
                .AddColumn("GridHidden").AsInt16().Nullable();

            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceSeries", "Ordinal",
                "Position of the column in the SELECT list of the Datasource Command, counting from 1. Charts take their series from the columns in this order. Rebuilt every time the Datasource is saved. Rows written before this column existed were numbered by Id.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceSeries", "RoleId",
                "The chart role this column has been explicitly assigned to, an enumeration id from DatasourceChartRole: 1=Category, 2=Value, 3=Series, 4=X, 5=Y, 6=Size, 7=Open, 8=High, 9=Low, 10=Close, 11=Minimum, 12=FirstQuartile, 13=Median, 14=ThirdQuartile, 15=Maximum, 16=Latitude, 17=Longitude, 18=Country, 19=Label, 20=Parent, 21=Start, 22=End, 23=Target, 24=Row, 25=Column, 26=Line, 27=SecondaryLine. NULL means the column has no explicit role: when the chart is drawn it is assigned a role by position, so most columns of most Datasources are NULL. A column holds at most one role.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceSeries", "RoleOrder",
                "Order among the columns assigned to the same RoleId, counting from 1, for roles that take several columns such as Value, where each column is drawn as its own series. NULL when RoleId is NULL.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceSeries", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceSeries", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceSeries", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceSeries", "GridHidden",
                "Whether this column is left out of the grid of the Datasource: NULL or 0 shown, 1 hidden. Set per column by the In grid switch of the Datasource builder and rebuilt with the other series rows every time the Datasource is saved. A hidden column is still returned by the Command and still drawn by the chart; it is only left out of the grid, on the server, so its values never reach the browser in the grid. The grid shows its columns in the order of the SELECT list, never in an order of its own. Has no effect when IncludeGrid on VisualisationRegistryDatasource is off.");
        }

        private static void AlterVisualisationRegistryDatasourceVersion(Migration migration)
        {
            migration.Alter.Table("VisualisationRegistryDatasourceVersion")
                .AddColumn("DisplayKindId").AsInt32().Nullable()
                .AddColumn("TemplateText").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("ColumnStart").AsInt32().Nullable()
                .AddColumn("RowStart").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceVersion", "DisplayKindId",
                "The DisplayKindId the Datasource held at this version. See the same column on VisualisationRegistryDatasource.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceVersion", "TemplateText",
                "The TemplateText the Datasource held at this version. See the same column on VisualisationRegistryDatasource.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceVersion", "Description",
                "The Description the Visualisation Registry Datasource carried at the moment this superseded version was copied out of the live row in VisualisationRegistryDatasource.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceVersion", "ColumnStart",
                "The ColumnStart the Datasource held at this version. See the same column on VisualisationRegistryDatasource.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryDatasourceVersion", "RowStart",
                "The RowStart the Datasource held at this version. See the same column on VisualisationRegistryDatasource.");
        }

        private static void AlterVisualisationRegistryParameter(Migration migration)
        {
            migration.Alter.Table("VisualisationRegistryParameter")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "VisualisationRegistryParameter", "Description",
                "Optional free text the user enters to describe what this Visualisation Registry Parameter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterVisualisationRegistryParameterVersion(Migration migration)
        {
            migration.Alter.Table("VisualisationRegistryParameterVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "VisualisationRegistryParameterVersion", "Description",
                "The Description the Visualisation Registry Parameter carried at the moment this superseded version was copied out of the live row in VisualisationRegistryParameter.");
        }

        private static void AlterVisualisationRegistryVersion(Migration migration)
        {
            migration.Alter.Table("VisualisationRegistryVersion")
                .AddColumn("ContextKindId").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("DefaultTemplateGuid").AsGuid().Nullable();

            SchemaComment.OnColumn(migration, "VisualisationRegistryVersion", "ContextKindId",
                "The value of ContextKindId at the time the version was recorded.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryVersion", "Description",
                "The Description the Visualisation Registry carried at the moment this superseded version was copied out of the live row in VisualisationRegistry.");
            SchemaComment.OnColumn(migration, "VisualisationRegistryVersion", "DefaultTemplateGuid",
                "The DefaultTemplateGuid the Visualisation Registry carried at the moment this superseded version was copied out of the live row in VisualisationRegistry.");
        }
    }
}