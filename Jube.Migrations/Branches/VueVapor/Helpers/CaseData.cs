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
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Globalization;
    using System.Linq;
    using FluentMigrator;
    using TemplateDialects;

    public static class CaseData
    {
        private static readonly string[] versionOneFormAndDisplayTables =
        [
            "CaseWorkflowForm", "CaseWorkflowFormVersion", "CaseWorkflowDisplay", "CaseWorkflowDisplayVersion"
        ];

        public static void SwitchOffLegalHoldWhereUnset(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "Case" SET "LegalHold" = 0 WHERE "LegalHold" IS NULL;
                                  """);
        }

        public static void WriteStatusTransitionsOfExistingCases(Migration migration)
        {
            migration.Execute.Sql(BuildCaseStatusTransitionSql("TRUE"));
        }

        public static void PutExistingFilesUnderANote(Migration migration)
        {
            migration.Execute.Sql("""
                                  DO $files$
                                  DECLARE
                                      file record;
                                      note integer;
                                  BEGIN
                                      FOR file IN
                                          SELECT f."Id", f."CaseKey", f."CaseKeyValue", f."CaseId", f."CreatedUser", f."CreatedDate"
                                          FROM "CaseFile" f
                                          WHERE f."CaseNoteId" IS NULL AND f."CaseResearchId" IS NULL
                                          ORDER BY f."Id"
                                      LOOP
                                          INSERT INTO "CaseNote" ("Note", "CaseKey", "CaseKeyValue", "CaseId", "CreatedUser", "CreatedDate",
                                                                  "SourceId", "KindId", "IsFinding", "Version")
                                          VALUES ('Migrated Document', file."CaseKey", file."CaseKeyValue", file."CaseId",
                                                  COALESCE(NULLIF(file."CreatedUser", ''), 'Administrator'), file."CreatedDate", 2, 4, FALSE, 1)
                                          RETURNING "Id" INTO note;

                                          UPDATE "CaseFile" SET "CaseNoteId" = note WHERE "Id" = file."Id";
                                      END LOOP;
                                  END
                                  $files$;
                                  """);
        }

        public static void MarkVersionOneFormsAndDisplays(Migration migration)
        {
            migration.Execute.WithConnection((connection, transaction) =>
            {
                foreach (var table in versionOneFormAndDisplayTables)
                {
                    MarkVersionOne(connection, transaction, table);
                }
            });
        }

        private static void MarkVersionOne(IDbConnection connection, IDbTransaction transaction, string table)
        {
            var ids = new List<long>();

            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandTimeout = 0;
                command.CommandText = $"""
                                       SELECT "Id", "Html" FROM "{table}"
                                       WHERE "TemplateDialectId" IS NULL AND "Html" IS NOT NULL
                                       ORDER BY "Id"
                                       """;

                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    if (VersionOneMarkup.IsVersionOne(reader.GetString(1)))
                    {
                        ids.Add(Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture));
                    }
                }
            }

            foreach (var chunk in ids.Chunk(1000))
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandTimeout = 0;
                command.CommandText = $"""
                                       UPDATE "{table}" SET "TemplateDialectId" = 1
                                       WHERE "TemplateDialectId" IS NULL AND "Id" IN ({string.Join(",", chunk)})
                                       """;
                command.ExecuteNonQuery();
            }
        }

        public static string BuildCaseStatusTransitionSql(string caseCondition) => $$"""
              INSERT INTO "CaseStatusTransition"
                  ("CaseId", "CaseWorkflowGuid", "CaseWorkflowStatusGuid", "PreviousCaseWorkflowStatusGuid",
                   "EnterReasonId", "EnteredDate", "EnteredUser", "ExitReasonId", "ExitedDate", "ExitedUser",
                   "DurationSeconds")
              WITH "Moves" AS (
                  SELECT e."CaseId", e."CreatedDate", e."CreatedUser",
                         CASE WHEN e."Before" ~* '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
                              THEN e."Before"::uuid END AS "FromGuid",
                         CASE WHEN e."After" ~* '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
                              THEN e."After"::uuid END AS "ToGuid",
                         ROW_NUMBER() OVER (PARTITION BY e."CaseId" ORDER BY e."CreatedDate", e."Id") AS "Position"
                  FROM "CaseEvent" e
                  WHERE e."CaseEventTypeId" = 9 AND e."CaseId" IS NOT NULL
              ),
              "Starts" AS (
                  SELECT c."Id" AS "CaseId", c."CaseWorkflowGuid",
                         COALESCE(m."FromGuid", c."CaseWorkflowStatusGuid") AS "StatusGuid",
                         NULL::uuid AS "PreviousGuid", 1 AS "EnterReasonId",
                         COALESCE(c."CreatedDate", m."CreatedDate") AS "EnteredDate", NULL::text AS "EnteredUser",
                         0 AS "Position"
                  FROM "Case" c
                  LEFT JOIN "Moves" m ON m."CaseId" = c."Id" AND m."Position" = 1
                  WHERE c."CaseWorkflowStatusGuid" IS NOT NULL AND ({{caseCondition}})
                    AND NOT EXISTS (SELECT 1 FROM "CaseStatusTransition" t WHERE t."CaseId" = c."Id")
                  UNION ALL
                  SELECT c."Id", c."CaseWorkflowGuid", m."ToGuid", m."FromGuid", 2, m."CreatedDate", m."CreatedUser",
                         m."Position"
                  FROM "Moves" m
                  JOIN "Case" c ON c."Id" = m."CaseId"
                  WHERE m."ToGuid" IS NOT NULL AND ({{caseCondition}})
                    AND NOT EXISTS (SELECT 1 FROM "CaseStatusTransition" t WHERE t."CaseId" = c."Id")
              ),
              "Spans" AS (
                  SELECT s.*, LEAD(s."EnteredDate") OVER (PARTITION BY s."CaseId" ORDER BY s."Position") AS "NextEntered",
                         LEAD(s."EnteredUser") OVER (PARTITION BY s."CaseId" ORDER BY s."Position") AS "NextUser"
                  FROM "Starts" s
              )
              SELECT sp."CaseId", sp."CaseWorkflowGuid", sp."StatusGuid", sp."PreviousGuid", sp."EnterReasonId",
                     sp."EnteredDate", sp."EnteredUser",
                     CASE WHEN sp."NextEntered" IS NOT NULL THEN 1
                          WHEN c."ClosedStatusId" = 3 AND c."ClosedDate" IS NOT NULL THEN 2 END,
                     CASE WHEN sp."NextEntered" IS NOT NULL THEN sp."NextEntered"
                          WHEN c."ClosedStatusId" = 3 AND c."ClosedDate" IS NOT NULL THEN c."ClosedDate" END,
                     CASE WHEN sp."NextEntered" IS NOT NULL THEN sp."NextUser"
                          WHEN c."ClosedStatusId" = 3 AND c."ClosedDate" IS NOT NULL THEN c."ClosedUser" END,
                     CASE WHEN COALESCE(sp."NextEntered",
                                        CASE WHEN c."ClosedStatusId" = 3 THEN c."ClosedDate" END) IS NOT NULL
                          THEN GREATEST(0, EXTRACT(EPOCH FROM (COALESCE(sp."NextEntered", c."ClosedDate")
                                                               - sp."EnteredDate")))::int END
              FROM "Spans" sp
              JOIN "Case" c ON c."Id" = sp."CaseId"
              WHERE sp."EnteredDate" IS NOT NULL AND sp."CaseWorkflowGuid" IS NOT NULL
              ORDER BY sp."CaseId", sp."Position";
              """;
    }
}