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

    public static class CacheSchema
    {
        public static void AlterTables(Migration migration)
        {
            AlterCacheSetHash(migration);
        }

        public static void AddIndexesToExistingTables(Migration migration)
        {
            migration.Execute.Sql(
                """CREATE INDEX ON "CacheSetHash_0" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted")""");

            migration.Execute.Sql(
                """CREATE INDEX ON "CacheSetHash_1" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted")""");

            migration.Execute.Sql(
                """CREATE INDEX ON "CacheSetHash_2" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted")""");

            migration.Execute.Sql(
                """CREATE INDEX ON "CacheSetHash_3" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted")""");
        }

        private static void AlterCacheSetHash(Migration migration)
        {
            migration.Alter.Table("CacheSetHash")
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0);

            migration.Execute.Sql(
                """CREATE INDEX "IX_CacheSetHash_Deleted" ON "CacheSetHash" ("Key", "Field") WHERE "Deleted" = 1""");

            SchemaComment.OnColumn(migration, "CacheSetHash", "Deleted",
                "0 while the field is in use, 1 once it has been logically deleted, which empties its values. The application database role has no DELETE grant, so a hash field is never removed physically by the application: setting the field again revives the row, and every read filters on Deleted = 0. The retention purge removes the rows with Deleted = 1 physically under the purge role, using the partial index IX_CacheSetHash_Deleted to find them.");
        }
    }
}