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

    [Migration(2026112001100000)]
    public class SeedAskJoobyDelegationDemonstration : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                            v_tenant integer := pg_temp.seed_tenant();
                            v_start timestamp := date_trunc('second', now() at time zone 'utc') - interval '5400 seconds';
                            v_root integer;
                            v_a integer;
                            v_b integer;
                            v_c integer;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedAskJoobyDelegationDemonstration') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "CreatedUser" = 'Analyst'
                                          AND "Task" = 'ASKTEXT') THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'ASKTEXT', 'Seven open cases are older than a week, and two of them involve the fraud model.', 2, 118000, v_start, 'Analyst', 1, 'a41f09c2', v_start) RETURNING "Id" INTO v_root;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","SettingsStamp","PlanAlignmentId","PlanStepNumber")
                            VALUES (v_tenant, v_root, 'case-analyst-summary-statistics', 1, 'Count the open cases older than a week.', 'Seven open cases are older than a week.', 2, 27000, v_start + interval '9 seconds', 'Analyst', NULL, 1, 1) RETURNING "Id" INTO v_a;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","SettingsStamp","PlanAlignmentId","PlanStepNumber")
                            VALUES (v_tenant, v_root, 'web-researcher', 1, 'Look up what usually makes a case stay open for more than a week.', 'Cases usually stay open while evidence is awaited from a customer.', 2, 31000, v_start + interval '70 seconds', 'Analyst', NULL, 2, NULL) RETURNING "Id" INTO v_b;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","SettingsStamp","PlanAlignmentId","PlanStepNumber")
                            VALUES (v_tenant, v_root, 'advanced-analytics-model-inspector', 1, 'Which of the seven older open cases name the fraud model?', 'Two of the seven older open cases name the fraud model.', 2, 24000, v_start + interval '90 seconds', 'Analyst', NULL, 1, 2) RETURNING "Id" INTO v_c;

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_root, 1, 'PLAN1', v_start + interval '2 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 2, 'PLAN2', v_start + interval '9 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 2, 'PLAN3', v_start + interval '36 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 11, 'DUP', v_start + interval '44 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 11, 'OFF', v_start + interval '58 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 2, 'PLAN4', v_start + interval '88 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 2, 'PLAN5', v_start + interval '114 seconds', 'Analyst', 0);

                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES
                                (v_root, 'WritePlan', '{"steps": []}'::jsonb, 'Plan recorded for this turn.', 1, 12, v_start + interval '2 seconds'),
                                (v_root, 'SpawnAgent', '{"agentType": "case-analyst-summary-statistics"}'::jsonb, 'Seven open cases are older than a week.', 1, 27000, v_start + interval '9 seconds'),
                                (v_root, 'SpawnAgent', '{"agentType": "case-analyst-summary-statistics"}'::jsonb, 'already reported this turn on the same task, so it has not been sent out again.', 1, 4, v_start + interval '44 seconds'),
                                (v_root, 'SpawnAgent', '{"agentType": "web-researcher"}'::jsonb, 'The plan has no open step for web-researcher, so it is not sent out yet.', 1, 3, v_start + interval '58 seconds'),
                                (v_root, 'SpawnAgent', '{"agentType": "web-researcher"}'::jsonb, 'Cases usually stay open while evidence is awaited from a customer.', 1, 31000, v_start + interval '70 seconds'),
                                (v_root, 'SpawnAgent', '{"agentType": "advanced-analytics-model-inspector"}'::jsonb, 'Two of the seven older open cases name the fraud model.', 1, 24000, v_start + interval '90 seconds');

                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES
                                (v_root, 1, 2300, 330, 0, 3, 4100, 600, v_start + interval '1 seconds'),
                                (v_root, 1, 3900, 90, 2100, 3, 1900, 400, v_start + interval '38 seconds'),
                                (v_root, 1, 5600, 120, 3900, 3, 2100, 420, v_start + interval '60 seconds'),
                                (v_root, 1, 6400, 160, 4700, 1, 2300, 430, v_start + interval '112 seconds'),
                                (v_a, 1, 2700, 210, 0, 1, 2600, 400, v_start + interval '10 seconds'),
                                (v_b, 1, 2500, 280, 0, 1, 3000, 450, v_start + interval '71 seconds'),
                                (v_c, 1, 2900, 230, 0, 1, 2700, 410, v_start + interval '91 seconds');

                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate") VALUES (v_root, 26300, 10700, 1420, 0.0339, 0.0339, v_now);
                        END
                        $seed$
                        """.Replace("PLAN1", PlanJson1).Replace("PLAN2", PlanJson2).Replace("PLAN3", PlanJson3)
                .Replace("PLAN4", PlanJson4).Replace("PLAN5", PlanJson5).Replace("DUP", Duplicate).Replace("OFF", OffPlan)
                .Replace("ASKTEXT", Ask));

            Execute.Sql(SeedAnchors.Done(nameof(SeedAskJoobyDelegationDemonstration)));
        }

        public override void Down()
        {
        }

        private const string Ask = "Which open cases are older than a week, and which of them involve the fraud model?";
        private const string Duplicate = """{"reason":"DuplicateSpawn","agent":"case-analyst-summary-statistics","alignment":3}""";
        private const string OffPlan = """{"reason":"OffPlanSpawn","agent":"web-researcher","alignment":2}""";
        private const string PlanJson1 = """{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the open cases older than a week","status":"pending","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count of the older open cases is returned"},{"number":2,"step":"Find which of them involve the fraud model","status":"pending","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"The cases that name the fraud model are listed"}],"changes":null}""";
        private const string PlanJson2 = """{"revision":2,"replan":false,"auto":true,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the open cases older than a week","status":"in_progress","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count of the older open cases is returned"},{"number":2,"step":"Find which of them involve the fraud model","status":"pending","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"The cases that name the fraud model are listed"}],"changes":[{"number":1,"from":"pending","to":"in_progress"}]}""";
        private const string PlanJson3 = """{"revision":3,"replan":false,"auto":true,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the open cases older than a week","status":"returned","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count of the older open cases is returned"},{"number":2,"step":"Find which of them involve the fraud model","status":"pending","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"The cases that name the fraud model are listed"}],"changes":[{"number":1,"from":"in_progress","to":"returned"}]}""";
        private const string PlanJson4 = """{"revision":4,"replan":false,"auto":false,"current":2,"reason":null,"steps":[{"number":1,"step":"Count the open cases older than a week","status":"done","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count of the older open cases is returned"},{"number":2,"step":"Find which of them involve the fraud model","status":"in_progress","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"The cases that name the fraud model are listed"}],"changes":[{"number":1,"from":"returned","to":"done"},{"number":2,"from":"pending","to":"in_progress"}]}""";
        private const string PlanJson5 = """{"revision":5,"replan":false,"auto":true,"current":2,"reason":null,"steps":[{"number":1,"step":"Count the open cases older than a week","status":"done","specialist":"case-analyst-summary-statistics","stable":"case-analyst","check":"A count of the older open cases is returned"},{"number":2,"step":"Find which of them involve the fraud model","status":"returned","specialist":"advanced-analytics-model-inspector","stable":"model-risk","check":"The cases that name the fraud model are listed"}],"changes":[{"number":2,"from":"in_progress","to":"returned"}]}""";
    }
}
