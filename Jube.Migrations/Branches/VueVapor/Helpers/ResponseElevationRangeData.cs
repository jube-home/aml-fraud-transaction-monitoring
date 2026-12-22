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

    public static class ResponseElevationRangeData
    {
        public const string CarryRuleNotificationsSql = """
                                                        DO $$
                                                        DECLARE
                                                            candidate record;
                                                            target integer;
                                                            target_guid uuid;
                                                            notifying integer;
                                                        BEGIN
                                                            FOR candidate IN
                                                                SELECT r."Id", r."Name", r."EntityAnalysisModelId" AS model,
                                                                       r."EnableResponseElevation", round(r."ResponseElevation"::numeric)::integer AS level,
                                                                       r."NotificationTypeId", r."NotificationDestination",
                                                                       r."NotificationSubject", r."NotificationBody"
                                                                FROM "EntityAnalysisModelActivationRule" r
                                                                WHERE coalesce(r."Deleted", 0) = 0 AND r."EnableNotification" = 1
                                                                ORDER BY r."EntityAnalysisModelId", r."Id"
                                                            LOOP
                                                                IF candidate."EnableResponseElevation" IS DISTINCT FROM 1 OR candidate.level IS NULL
                                                                   OR candidate.model IS NULL THEN
                                                                    RAISE NOTICE 'Model %: the notification of activation rule % (%) was not carried onto a response elevation range because the rule does not elevate the response; the rule still sends it on each activation, as in version 1.',
                                                                        candidate.model, candidate."Id", candidate."Name";
                                                                    CONTINUE;
                                                                END IF;

                                                                SELECT count(*) INTO notifying
                                                                FROM "EntityAnalysisModelActivationRule" o
                                                                WHERE coalesce(o."Deleted", 0) = 0 AND o."EnableNotification" = 1
                                                                  AND o."EnableResponseElevation" = 1
                                                                  AND o."EntityAnalysisModelId" = candidate.model
                                                                  AND round(o."ResponseElevation"::numeric)::integer = candidate.level;

                                                                IF notifying <> 1 THEN
                                                                    RAISE NOTICE 'Model %: % activation rules at response elevation level % have a notification, so none was carried onto its range (rule % is one of them); each rule still sends its own, as in version 1.',
                                                                        candidate.model, notifying, candidate.level, candidate."Id";
                                                                    CONTINUE;
                                                                END IF;

                                                                IF coalesce(candidate."NotificationDestination", '') = '' OR candidate."NotificationTypeId" IS NULL THEN
                                                                    RAISE NOTICE 'Model %: the notification of activation rule % (%) names no channel or destination and was not carried onto a range; it is not sent.',
                                                                        candidate.model, candidate."Id", candidate."Name";
                                                                    CONTINUE;
                                                                END IF;

                                                                SELECT g."Id", g."Guid" INTO target, target_guid
                                                                FROM "EntityAnalysisModelResponseElevationRange" g
                                                                WHERE g."EntityAnalysisModelId" = candidate.model
                                                                  AND coalesce(g."Deleted", 0) = 0
                                                                  AND g."Minimum" = candidate.level AND g."Maximum" = candidate.level
                                                                  AND coalesce(g."EnableNotification", 0) = 0
                                                                  AND coalesce(g."NotificationDestination", '') = ''
                                                                ORDER BY g."Id"
                                                                LIMIT 1;

                                                                IF target IS NULL THEN
                                                                    RAISE NOTICE 'Model %: the notification of activation rule % was not carried because level % has no range of its own that is free of a notification; the rule still sends it on each activation, as in version 1.',
                                                                        candidate.model, candidate."Id", candidate.level;
                                                                    CONTINUE;
                                                                END IF;

                                                                UPDATE "EntityAnalysisModelResponseElevationRange"
                                                                SET "EnableNotification" = 1,
                                                                    "NotificationTypeId" = candidate."NotificationTypeId",
                                                                    "NotificationDestination" = candidate."NotificationDestination",
                                                                    "NotificationSubject" = candidate."NotificationSubject",
                                                                    "NotificationBody" = candidate."NotificationBody",
                                                                    "UpdatedDate" = now() at time zone 'utc',
                                                                    "UpdatedUser" = 'Administrator'
                                                                WHERE "Id" = target;

                                                                UPDATE "EntityAnalysisModelActivationRule"
                                                                SET "NotificationCarriedToRangeGuid" = target_guid
                                                                WHERE "Id" = candidate."Id";

                                                                UPDATE "EntityAnalysisModelActivationRuleVersion"
                                                                SET "NotificationCarriedToRangeGuid" = target_guid
                                                                WHERE "EntityAnalysisModelActivationRuleId" = candidate."Id";

                                                                RAISE NOTICE 'Model %: the notification of activation rule % (%) was carried onto the response elevation range of level %.',
                                                                    candidate.model, candidate."Id", candidate."Name", candidate.level;
                                                            END LOOP;
                                                        END $$;
                                                        """;

        public static void CarryResponseElevationsOntoRanges(Migration migration)
        {
            migration.Execute.Sql("""
                                  DO $$
                                  DECLARE collision record;
                                  BEGIN
                                      FOR collision IN
                                          SELECT "EntityAnalysisModelId" AS model, round("ResponseElevation"::numeric)::integer AS level,
                                                 count(DISTINCT "ResponseElevation") AS originals
                                          FROM "EntityAnalysisModelActivationRule"
                                          WHERE coalesce("Deleted", 0) = 0 AND "EnableResponseElevation" = 1
                                            AND "ResponseElevation" IS NOT NULL
                                          GROUP BY "EntityAnalysisModelId", round("ResponseElevation"::numeric)::integer
                                          HAVING count(DISTINCT "ResponseElevation") > 1
                                      LOOP
                                          RAISE NOTICE 'Model % has % distinct response elevations that round to %; they share one range and must be reviewed by hand.',
                                              collision.model, collision.originals, collision.level;
                                      END LOOP;
                                  END $$;

                                  DO $$
                                  DECLARE notifying record;
                                  BEGIN
                                      FOR notifying IN
                                          SELECT "EntityAnalysisModelId" AS model, count(*) AS rules
                                          FROM "EntityAnalysisModelActivationRule"
                                          WHERE coalesce("Deleted", 0) = 0 AND "EnableNotification" = 1
                                          GROUP BY "EntityAnalysisModelId"
                                      LOOP
                                          RAISE NOTICE 'Model % has % activation rules with a notification enabled; a notification is carried onto the range of its level where that is unambiguous, and otherwise the rule still sends it as in version 1.',
                                              notifying.model, notifying.rules;
                                      END LOOP;
                                  END $$;

                                  INSERT INTO "EntityAnalysisModelResponseElevationRange"
                                      ("Guid", "EntityAnalysisModelId", "Name", "Minimum", "Maximum", "Decline", "Hold", "Locked",
                                       "Active", "Content", "Redirect", "ForeColor", "BackColor", "EnableHttpEndpoint",
                                       "EnableNotification", "CreatedDate", "CreatedUser", "Deleted", "Version")
                                  SELECT md5('jube-seed:EntityAnalysisModelResponseElevationRange:' || (SELECT mm."Guid" FROM "EntityAnalysisModel" mm WHERE mm."Id" = r."EntityAnalysisModelId") || '/Level ' || r."Level")::uuid,
                                         r."EntityAnalysisModelId", 'Level ' || r."Level", r."Level", r."Level",
                                         0, 0, 0, 1, r."ResponseElevationContent", r."ResponseElevationRedirect",
                                         r."ResponseElevationForeColor", r."ResponseElevationBackColor", 0, 0,
                                         now() at time zone 'utc', 'Administrator', 0, 1
                                  FROM (
                                      SELECT DISTINCT ON (e."EntityAnalysisModelId", e."Level")
                                             e."EntityAnalysisModelId", e."Level",
                                             e."ResponseElevationContent", e."ResponseElevationRedirect",
                                             e."ResponseElevationForeColor", e."ResponseElevationBackColor"
                                      FROM (
                                          SELECT c."EntityAnalysisModelId", round(c."ResponseElevation"::numeric)::integer AS "Level",
                                                 c."ResponseElevationContent", c."ResponseElevationRedirect",
                                                 c."ResponseElevationForeColor", c."ResponseElevationBackColor", 0 AS "Source", c."Id"
                                          FROM "EntityAnalysisModelActivationRule" c
                                          WHERE coalesce(c."Deleted", 0) = 0 AND c."EnableResponseElevation" = 1
                                            AND c."ResponseElevation" IS NOT NULL AND c."EntityAnalysisModelId" IS NOT NULL
                                          UNION ALL
                                          SELECT c."EntityAnalysisModelId", round(v."ResponseElevation"::numeric)::integer,
                                                 v."ResponseElevationContent", v."ResponseElevationRedirect",
                                                 v."ResponseElevationForeColor", v."ResponseElevationBackColor", 1, v."Id"
                                          FROM "EntityAnalysisModelActivationRuleVersion" v
                                          JOIN "EntityAnalysisModelActivationRule" c ON c."Id" = v."EntityAnalysisModelActivationRuleId"
                                          WHERE coalesce(c."Deleted", 0) = 0 AND v."EnableResponseElevation" = 1
                                            AND v."ResponseElevation" IS NOT NULL AND c."EntityAnalysisModelId" IS NOT NULL
                                            AND EXISTS (SELECT 1 FROM "EntityApproval" a
                                                        WHERE a."EntityApprovalKindId" = 16 AND a."EntityId" = c."Id"
                                                          AND a."EntityVersion" = coalesce(v."Version", 1) AND a."StateId" = 1)
                                      ) e
                                      ORDER BY e."EntityAnalysisModelId", e."Level", e."Source", e."Id"
                                  ) r;

                                  INSERT INTO "EntityApproval" ("TenantRegistryId", "EntityApprovalKindId", "EntityId",
                                      "EntityVersion", "StateId", "CreatedDate", "CreatedUser", "Guid")
                                  SELECT m."TenantRegistryId", 19, r."Id", coalesce(r."Version", 1), 1,
                                         now() at time zone 'utc',
                                         CASE WHEN s.n = 1 THEN 'Administrator' ELSE 'Administrator' || s.n::text END,
                                         md5('jube-seed:EntityApproval:19/' || r."Guid" || '/' || coalesce(r."Version", 1) || '/' || s.n)::uuid
                                  FROM "EntityAnalysisModelResponseElevationRange" r
                                  JOIN "EntityAnalysisModel" m ON m."Id" = r."EntityAnalysisModelId"
                                  CROSS JOIN generate_series(1, greatest(5, (
                                      SELECT coalesce(max(a."Approvers"), 0)
                                      FROM (
                                          SELECT count(DISTINCT lower("CreatedUser")) AS "Approvers"
                                          FROM "EntityApproval"
                                          WHERE "StateId" = 1
                                          GROUP BY "EntityApprovalKindId", "EntityId", "EntityVersion"
                                      ) a
                                  ))::integer) AS s(n)
                                  WHERE coalesce(r."Deleted", 0) = 0 AND m."TenantRegistryId" IS NOT NULL;

                                  ALTER TABLE "EntityAnalysisModelActivationRule"
                                      ALTER COLUMN "ResponseElevation" TYPE integer USING round("ResponseElevation"::numeric)::integer;
                                  ALTER TABLE "EntityAnalysisModelActivationRuleVersion"
                                      ALTER COLUMN "ResponseElevation" TYPE integer USING round("ResponseElevation"::numeric)::integer;
                                  """);
        }

        public static void CarryRuleNotificationsOntoRanges(Migration migration)
        {
            migration.Execute.Sql(CarryRuleNotificationsSql);
        }
    }
}