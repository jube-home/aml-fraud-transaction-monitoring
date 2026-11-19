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
    [Migration(2026111904000000)]
    public class AddLogicalDeletionToInboundQueueAndCacheHash : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        ALTER TABLE public."CacheSetHash" ADD COLUMN "Deleted" smallint NOT NULL DEFAULT 0;

                        COMMENT ON COLUMN public."CacheSetHash"."Deleted" IS '0 while the field is in use, 1 once it has been logically deleted, which empties its values. The application database role has no DELETE grant, so a hash field is never removed physically by the application: setting the field again revives the row, and every read filters on Deleted = 0.';

                        DO $cachehash$
                        DECLARE
                            r record;
                        BEGIN
                            FOR r IN SELECT i.schemaname, i.indexname
                                     FROM pg_indexes i
                                     WHERE i.schemaname = 'public'
                                       AND i.tablename LIKE 'CacheSetHash\_%'
                                       AND i.indexdef LIKE '%("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue")'
                            LOOP
                                EXECUTE format('DROP INDEX %I.%I', r.schemaname, r.indexname);
                            END LOOP;
                        END
                        $cachehash$;

                        CREATE INDEX ON public."CacheSetHash_0" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
                        CREATE INDEX ON public."CacheSetHash_1" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
                        CREATE INDEX ON public."CacheSetHash_2" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
                        CREATE INDEX ON public."CacheSetHash_3" ("Key", "Field") INCLUDE ("ByteValue", "IntValue", "FloatValue", "Deleted");
                        """);

            Execute.Sql("""
                        DO $archivekey$
                        BEGIN
                            IF (SELECT greatest(coalesce(reltuples, 0), 0) FROM pg_class WHERE oid = 'public."ArchiveKey"'::regclass) < 1000000 THEN
                                DROP INDEX IF EXISTS public."IX_ArchiveKey_Key_KeyValueString";
                                DROP INDEX IF EXISTS public."IX_ArchiveKey_Key_KeyValueInteger";
                                DROP INDEX IF EXISTS public."IX_ArchiveKey_Key_KeyValueFloat";
                                DROP INDEX IF EXISTS public."IX_ArchiveKey_Key_KeyValueBoolean";
                                DROP INDEX IF EXISTS public."IX_ArchiveKey_Key_KeyValueDate";
                                DROP INDEX IF EXISTS public."IX_ArchiveKey_EntryGuid";

                                CREATE INDEX "IX_ArchiveKey_Key_KeyValueString" ON public."ArchiveKey" ("Key", "KeyValueString") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
                                CREATE INDEX "IX_ArchiveKey_Key_KeyValueInteger" ON public."ArchiveKey" ("Key", "KeyValueInteger") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
                                CREATE INDEX "IX_ArchiveKey_Key_KeyValueFloat" ON public."ArchiveKey" ("Key", "KeyValueFloat") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
                                CREATE INDEX "IX_ArchiveKey_Key_KeyValueBoolean" ON public."ArchiveKey" ("Key", "KeyValueBoolean") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
                                CREATE INDEX "IX_ArchiveKey_Key_KeyValueDate" ON public."ArchiveKey" ("Key", "KeyValueDate") INCLUDE ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
                                CREATE INDEX "IX_ArchiveKey_EntryGuid" ON public."ArchiveKey" ("EntityAnalysisModelInstanceEntryGuid") INCLUDE ("Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueLong", "Version") WHERE "Deleted" = 0;
                            END IF;
                        END
                        $archivekey$;
                        """);

            Execute.Sql("""
                        COMMENT ON COLUMN public."TransactionInboundQueue"."StatusId" IS 'Enumeration (TransactionInboundQueueStatus): 1 Pending, 2 Processing (claimed by a node), 3 Dead (gave up; kept for an operator to requeue or delete), 4 Completed and 5 Deleted (logical removals with the payload emptied; the retention purge removes them physically under the purge role).';
                        """);
        }

        public override void Down()
        {
        }
    }
}
