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

namespace Jube.Migrations.Branches.VueVapor
{
    using FluentMigrator;

    [Migration(2026112414300000)]
    public class CarryRuleNotificationsOntoResponseElevationRanges : Migration
    {
        public const string Sql = """
                                  DO $$
                                  DECLARE
                                      candidate record;
                                      target integer;
                                      notifying integer;
                                  BEGIN
                                      FOR candidate IN
                                          SELECT r."Id", r."Name", r."EntityAnalysisModelId" AS model,
                                                 r."EnableResponseElevation", r."ResponseElevation"::integer AS level,
                                                 r."NotificationTypeId", r."NotificationDestination",
                                                 r."NotificationSubject", r."NotificationBody"
                                          FROM public."EntityAnalysisModelActivationRule" r
                                          WHERE coalesce(r."Deleted", 0) = 0 AND r."EnableNotification" = 1
                                          ORDER BY r."EntityAnalysisModelId", r."Id"
                                      LOOP
                                          IF candidate."EnableResponseElevation" IS DISTINCT FROM 1 OR candidate.level IS NULL
                                             OR candidate.model IS NULL THEN
                                              RAISE NOTICE 'Model %: the notification of activation rule % (%) was not carried onto a response elevation range because the rule does not elevate the response; set the notification up on a range by hand.',
                                                  candidate.model, candidate."Id", candidate."Name";
                                              CONTINUE;
                                          END IF;

                                          SELECT count(*) INTO notifying
                                          FROM public."EntityAnalysisModelActivationRule" o
                                          WHERE coalesce(o."Deleted", 0) = 0 AND o."EnableNotification" = 1
                                            AND o."EnableResponseElevation" = 1
                                            AND o."EntityAnalysisModelId" = candidate.model
                                            AND o."ResponseElevation"::integer = candidate.level;

                                          IF notifying <> 1 THEN
                                              RAISE NOTICE 'Model %: % activation rules at response elevation level % have a notification, so none was carried onto its range (rule % is one of them); choose the notification for that range by hand.',
                                                  candidate.model, notifying, candidate.level, candidate."Id";
                                              CONTINUE;
                                          END IF;

                                          IF coalesce(candidate."NotificationDestination", '') = '' OR candidate."NotificationTypeId" IS NULL THEN
                                              RAISE NOTICE 'Model %: the notification of activation rule % (%) names no channel or destination and was not carried onto a range.',
                                                  candidate.model, candidate."Id", candidate."Name";
                                              CONTINUE;
                                          END IF;

                                          SELECT g."Id" INTO target
                                          FROM public."EntityAnalysisModelResponseElevationRange" g
                                          WHERE g."EntityAnalysisModelId" = candidate.model
                                            AND coalesce(g."Deleted", 0) = 0
                                            AND g."Minimum" = candidate.level AND g."Maximum" = candidate.level
                                            AND coalesce(g."EnableNotification", 0) = 0
                                            AND coalesce(g."NotificationDestination", '') = ''
                                          ORDER BY g."Id"
                                          LIMIT 1;

                                          IF target IS NULL THEN
                                              RAISE NOTICE 'Model %: the notification of activation rule % was not carried because level % has no range of its own that is free of a notification; set it up on a range by hand.',
                                                  candidate.model, candidate."Id", candidate.level;
                                              CONTINUE;
                                          END IF;

                                          UPDATE public."EntityAnalysisModelResponseElevationRange"
                                          SET "EnableNotification" = 1,
                                              "NotificationTypeId" = candidate."NotificationTypeId",
                                              "NotificationDestination" = candidate."NotificationDestination",
                                              "NotificationSubject" = candidate."NotificationSubject",
                                              "NotificationBody" = candidate."NotificationBody",
                                              "UpdatedDate" = now() at time zone 'utc',
                                              "UpdatedUser" = 'Administrator'
                                          WHERE "Id" = target;

                                          RAISE NOTICE 'Model %: the notification of activation rule % (%) was carried onto the response elevation range of level %.',
                                              candidate.model, candidate."Id", candidate."Name", candidate.level;
                                      END LOOP;
                                  END $$;
                                  """;

        public override void Up()
        {
            Execute.Sql(Sql);
        }

        public override void Down()
        {
        }
    }
}
