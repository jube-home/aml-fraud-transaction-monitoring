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


using FluentMigrator;

namespace Jube.Migrations.Branches.ArchiveKeyIndexing
{
    [Migration(2026112101000000, TransactionBehavior.None)]
    public class AddArchiveKeyForeignKeyIndex : Migration
    {
        public override void Up()
        {
            Execute.Sql("""CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_EntryGuid_Fk" ON public."ArchiveKey" ("EntityAnalysisModelInstanceEntryGuid")""");

            Execute.Sql("""COMMENT ON INDEX public."IX_ArchiveKey_EntryGuid_Fk" IS 'Plain, narrow index on the Archive foreign key. The covering ArchiveKey indexes are partial on Deleted = 0, so they cannot answer the foreign key check made when an Archive row is physically deleted, nor the purge and erasure deletes, which carry no Deleted predicate.'""");
        }

        public override void Down()
        {
        }
    }
}
