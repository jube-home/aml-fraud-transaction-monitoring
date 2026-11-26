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

namespace Jube.Migrations.Branches.DescriptionEverywhere
{
    using FluentMigrator;

    [Migration(2026112011500000)]
    public class MirrorMissingColumnsOnVersionTables : Migration
    {
        public override void Up()
        {
            AddVersionColumn("CaseWorkflowVersion", "VisualisationRegistryGuid", "uuid");
            AddVersionColumn("EntityAnalysisModelVersion", "CacheTtlInterval", "text");
            AddVersionColumn("EntityAnalysisModelVersion", "CacheTtlIntervalValue", "integer");
            AddVersionColumn("EntityAnalysisModelVersion", "EnableActivationArchive", "smallint");
            AddVersionColumn("EntityAnalysisModelVersion", "EnableActivationWatcher", "smallint");
            AddVersionColumn("EntityAnalysisModelVersion", "EnableResponseElevationLimit", "smallint");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "AnomalyReportJson", "text");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "BaseRate", "double precision");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "Bootstrap", "smallint");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "BootstrapMethod", "character varying(64)");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "BootstrapRowsAdded", "integer");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "BootstrapTo", "integer");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "BootstrapWeightFactor", "double precision");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "CalibrationMethodId", "smallint");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "CategoricalOptionsJson", "text");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "ChallengerModelBaseProbability", "double precision");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "DataSourceId", "smallint");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "ExhaustiveInstanceCsvId", "integer");
            AddVersionColumn("ExhaustiveSearchInstanceVersion", "ExhaustiveInstanceJsonId", "integer");
        }

        public override void Down()
        {
        }

        private void AddVersionColumn(string table, string column, string type)
        {
            Execute.Sql($"ALTER TABLE \"{table}\" ADD COLUMN IF NOT EXISTS \"{column}\" {type}");
        }
    }
}
