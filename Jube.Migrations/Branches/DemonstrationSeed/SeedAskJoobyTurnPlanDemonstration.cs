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

namespace Jube.Migrations.Branches.DemonstrationSeed
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(2026112000000000)]
    public class SeedAskJoobyTurnPlanDemonstration : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_run integer;
                            v_start timestamp;
                            v_conversation integer;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedAskJoobyTurnPlanDemonstration') THEN
                                RETURN;
                            END IF;

                            SELECT "Id", "CreatedDate" INTO v_run, v_start FROM "AskJoobyRun"
                            WHERE "TenantRegistryId" = v_tenant AND "ParentAskJoobyRunId" IS NULL AND "CreatedUser" = 'Analyst'
                              AND "Task" = 'Which cases need attention this week?' ORDER BY "Id" LIMIT 1;

                            IF v_run IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedAskJoobyTurnPlanDemonstration', 'v_run could not be resolved.');
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyTurnEvent" WHERE "AskJoobyRunId" = v_run AND "KindId" = 1) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_run, 1, 'PLAN1', v_start + interval '2 seconds', 'Analyst', 0),
                                (v_tenant, v_run, 3, '{"call":2,"reason":"first","characters":612}', v_start + interval '4 seconds', 'Analyst', 0),
                                (v_tenant, v_run, 2, 'PLAN2', v_start + interval '170 seconds', 'Analyst', 0),
                                (v_tenant, v_run, 3, '{"call":3,"reason":"delegation","characters":640}', v_start + interval '171 seconds', 'Analyst', 0),
                                (v_tenant, v_run, 2, 'PLAN3', v_start + interval '600 seconds', 'Analyst', 0);

                            IF EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "TenantRegistryId" = v_tenant AND "CreatedUser" = 'Administrator'
                                          AND "Title" = 'Which cases need attention this week?' AND coalesce("Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyConversation" ("TenantRegistryId","Guid","Title","CreatedDate","CreatedUser","UpdatedDate","UpdatedUser","Deleted","Version")
                            VALUES (v_tenant, pg_temp.seed_guid('AskJoobyConversation', 'Which cases need attention this week?'), 'Which cases need attention this week?', now() at time zone 'utc' - interval '30 minutes', 'Administrator', now() at time zone 'utc' - interval '28 minutes', 'Administrator', 0, 1)
                            RETURNING "Id" INTO v_conversation;

                            INSERT INTO "AskJoobyMessage" ("AskJoobyConversationId","RoleId","Content","CreatedDate","EntryTypeId","Detail") VALUES
                                (v_conversation, 1, 'Which cases need attention this week?', now() at time zone 'utc' - interval '30 minutes', 1, NULL),
                                (v_conversation, NULL, 'Plan: 2 of 3 steps done', now() at time zone 'utc' - interval '29 minutes', 9, 'PLAN3'),
                                (v_conversation, 2, 'Forty one cases are open across three workflows, and new cases rose from six to fourteen a day. The model drift check was the last step and was not reached.', now() at time zone 'utc' - interval '28 minutes', 1, NULL);
                        END
                        $seed$
                        """.Replace("PLAN1", PlanJson1).Replace("PLAN2", PlanJson2).Replace("PLAN3", PlanJson3));

            Execute.Sql(SeedAnchors.Done(nameof(SeedAskJoobyTurnPlanDemonstration)));
        }

        public override void Down()
        {
        }

        private const string PlanJson1 = """{"revision":1,"replan":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the open cases by workflow","status":"in_progress","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count per workflow is returned"},{"number":2,"step":"Look at how new cases trend over the week","status":"pending","specialist":"case-analyst-trend","stable":"case-analyst","check":"A daily series is returned"},{"number":3,"step":"Check the fraud model for drift","status":"pending","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"A drift figure is returned"}]}""";
        private const string PlanJson2 = """{"revision":2,"replan":false,"current":2,"reason":null,"steps":[{"number":1,"step":"Count the open cases by workflow","status":"done","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count per workflow is returned"},{"number":2,"step":"Look at how new cases trend over the week","status":"in_progress","specialist":"case-analyst-trend","stable":"case-analyst","check":"A daily series is returned"},{"number":3,"step":"Check the fraud model for drift","status":"pending","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"A drift figure is returned"}]}""";
        private const string PlanJson3 = """{"revision":3,"replan":false,"current":3,"reason":null,"steps":[{"number":1,"step":"Count the open cases by workflow","status":"done","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count per workflow is returned"},{"number":2,"step":"Look at how new cases trend over the week","status":"done","specialist":"case-analyst-trend","stable":"case-analyst","check":"A daily series is returned"},{"number":3,"step":"Check the fraud model for drift","status":"in_progress","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"A drift figure is returned"}]}""";
    }
}
