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

    public static class VisualisationData
    {
        public static void OrderSeriesAndSetDisplayKinds(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "VisualisationRegistryDatasourceSeries" s
                                  SET "Ordinal" = ordered.position
                                  FROM (
                                      SELECT "Id",
                                             ROW_NUMBER() OVER (PARTITION BY "VisualisationRegistryDatasourceId" ORDER BY "Id") AS position
                                      FROM "VisualisationRegistryDatasourceSeries"
                                  ) ordered
                                  WHERE s."Id" = ordered."Id";
                                  """);

            migration.Execute.Sql("""
                                  UPDATE "VisualisationRegistryDatasource"
                                  SET "DisplayKindId" = 11
                                  WHERE "DisplayKindId" IS NULL
                                    AND "Name" = 'ExamplePie'
                                    AND "CreatedUser" = 'Administrator'
                                    AND "VisualisationText" LIKE '%type: "pie"%';

                                  UPDATE "VisualisationRegistryDatasource"
                                  SET "DisplayKindId" = 2
                                  WHERE "DisplayKindId" IS NULL
                                    AND "Name" = 'ExampleBar'
                                    AND "CreatedUser" = 'Administrator'
                                    AND "VisualisationText" LIKE '%type: "bar"%';

                                  UPDATE "VisualisationRegistryDatasource"
                                  SET "IncludeGrid" = 1
                                  WHERE ("DisplayKindId" IS NULL OR "DisplayKindId" = 0)
                                    AND ("IncludeGrid" IS NULL OR "IncludeGrid" = 0);

                                  UPDATE "VisualisationRegistryDatasourceVersion"
                                  SET "IncludeGrid" = 1
                                  WHERE ("DisplayKindId" IS NULL OR "DisplayKindId" = 0)
                                    AND ("IncludeGrid" IS NULL OR "IncludeGrid" = 0);
                                  """);
        }

        public static void SetContextKindOfExistingVisualisations(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "VisualisationRegistry" SET "ContextKindId" = CASE WHEN "ShowInDirectory" = 1 THEN 1 ELSE 2 END;
                                  UPDATE "VisualisationRegistryVersion" SET "ContextKindId" = CASE WHEN "ShowInDirectory" = 1 THEN 1 ELSE 2 END;
                                  """);
        }
    }
}
