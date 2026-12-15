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

    public static class ArchiveSchema
    {
        public static void AlterTables(Migration migration)
        {
            AlterArchive(migration);
            AlterArchiveKey(migration);
            AlterArchiveVersion(migration);
        }

        public static void AddEntryGuidIndexWhereArchiveKeyIsSmall(Migration migration)
        {
            migration.Execute.Sql("""
                                  DO $archivekey$
                                  BEGIN
                                      IF (SELECT reltuples FROM pg_class WHERE oid = '"ArchiveKey"'::regclass) < 1000000 THEN
                                          CREATE INDEX IF NOT EXISTS "IX_ArchiveKey_EntryGuid" ON "ArchiveKey" ("EntityAnalysisModelInstanceEntryGuid")
                                              INCLUDE ("Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueLong", "Version");
                                      END IF;
                                  END
                                  $archivekey$;
                                  """);
        }

        private static void AlterArchive(Migration migration)
        {
            migration.Alter.Table("Archive")
                .AddColumn("LastRewrittenDate").AsDateTime().Nullable()
                .AddColumn("ResponseElevationOutcomeId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("BatchedDate").AsDateTime().Nullable();

            SchemaComment.OnColumn(migration, "Archive", "BatchedDate",
                "When the row was written by a bulk insert, UTC; CreatedDate is when the transaction was queued");
            SchemaComment.OnColumn(migration, "Archive", "CreatedDate",
                "When the platform first processed the transaction, in UTC. Reprocessing does not change it; see LastRewrittenDate for when a record was last rewritten.");
            SchemaComment.OnColumn(migration, "Archive", "LastRewrittenDate",
                "When reprocessing last rewrote this record, in UTC. Null for a record that reprocessing has never rewritten, and for a record a replay found already equal to its replay and so left alone. CreatedDate is never moved by a replay and keeps the time the platform first processed the transaction; this column is the only mark of a rewrite, alongside Version and EntityAnalysisModelsReprocessingRuleInstanceId.");
            SchemaComment.OnColumn(migration, "Archive", "ResponseElevationOutcomeId",
                "Enumeration (ResponseElevationOutcome): 0 None, 1 Hold, 2 Decline. What the response elevation range of the transaction did at the time it was processed, stamped once from the same resolution that raises the payment hold: 1 when the range holds, so the payment waited for a person to release or refuse it, 2 when the range declines, and 0 when the elevation fell in no range, in a range that neither holds nor declines, or when an Inline Script vetoed the hold. The outcomes are exclusive, a transaction being exactly one of them, and a range that carries both flags resolves to 2, Decline. It never changes when the hold is later released or refused, nor when reprocessing rewrites the record. The payload carries the same id as responseElevationOutcomeId.");
        }

        private static void AlterArchiveKey(Migration migration)
        {
            migration.Alter.Table("ArchiveKey")
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable();

            SchemaComment.OnTable(migration, "ArchiveKey",
                "One typed row per archived transaction and field flagged Archive Key, written by the engine beside the Archive row. It is the only index the Case and Cases pages use to find the transactions carrying a value in a field (journal, lanes, drill, suppression, holds, graph): a field that is not flagged Archive Key cannot be looked up. Request XPath fields are processing type 1 and are unique per transaction and key.");
            SchemaComment.OnColumn(migration, "ArchiveKey", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ArchiveKey", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ArchiveKey", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void AlterArchiveVersion(Migration migration)
        {
            migration.Alter.Table("ArchiveVersion")
                .AddColumn("LastRewrittenDate").AsDateTime().Nullable()
                .AddColumn("ResponseElevationOutcomeId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("BatchedDate").AsDateTime().Nullable();

            SchemaComment.OnColumn(migration, "ArchiveVersion", "BatchedDate",
                "When the superseded record was written by a bulk insert, in UTC, copied from Archive.BatchedDate at the moment the record was versioned. Null for a record written before the column existed.");
            SchemaComment.OnColumn(migration, "ArchiveVersion", "LastRewrittenDate",
                "When reprocessing last rewrote the superseded record before it was superseded, in UTC, copied from Archive.LastRewrittenDate at the moment the record was versioned. Null when the superseded record had never been rewritten.");
            SchemaComment.OnColumn(migration, "ArchiveVersion", "ResponseElevationOutcomeId",
                "Enumeration (ResponseElevationOutcome): 0 None, 1 Hold, 2 Decline, copied from Archive.ResponseElevationOutcomeId at the moment the record was versioned. The outcomes are exclusive, a transaction being exactly one of them.");
        }
    }
}