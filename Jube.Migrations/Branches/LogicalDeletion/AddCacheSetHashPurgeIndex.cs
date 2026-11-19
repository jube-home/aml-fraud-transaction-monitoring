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

using FluentMigrator;

namespace Jube.Migrations.Branches.LogicalDeletion
{
    [Migration(2026111905000000)]
    public class AddCacheSetHashPurgeIndex : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        CREATE INDEX IF NOT EXISTS "IX_CacheSetHash_Deleted" ON public."CacheSetHash" ("Key", "Field") WHERE "Deleted" = 1;

                        COMMENT ON COLUMN public."CacheSetHash"."Deleted" IS '0 while the field is in use, 1 once it has been logically deleted, which empties its values. The application database role has no DELETE grant, so a hash field is never removed physically by the application: setting the field again revives the row, and every read filters on Deleted = 0. The retention purge removes the rows with Deleted = 1 physically under the purge role, using the partial index IX_CacheSetHash_Deleted to find them.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
