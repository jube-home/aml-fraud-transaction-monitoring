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

    [Migration(2026112003100000)]
    public class SeedAskJoobyDriftDemonstration : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                            v_tenant integer := pg_temp.seed_tenant();
                            v_start timestamp := date_trunc('second', now() at time zone 'utc') - interval '2700 seconds';
                            v_root integer;
                            v_a integer;
                            v_b integer;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedAskJoobyDriftDemonstration') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "CreatedUser" = 'Analyst'
                                          AND "Task" = 'ASKTEXT') THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'ASKTEXT', 'The two newest rules are the only ones that changed this week. I stopped before checking who changed them, because the turn had moved away from the question.', 2, 96000, v_start, 'Analyst', 16, 'a41f09c2', v_start) RETURNING "Id" INTO v_root;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","SettingsStamp","PlanAlignmentId","PlanStepNumber")
                            VALUES (v_tenant, v_root, 'web-researcher', 1, 'Look up general guidance on rule governance.', 'Rule governance guidance generally asks for an owner for every rule.', 2, 22000, v_start + interval '34 seconds', 'Analyst', NULL, 2, NULL) RETURNING "Id" INTO v_a;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","SettingsStamp","PlanAlignmentId","PlanStepNumber")
                            VALUES (v_tenant, v_root, 'case-analyst', 1, 'Describe how cases are normally closed.', 'Cases are closed by an analyst once the outcome is recorded.', 2, 19000, v_start + interval '60 seconds', 'Analyst', NULL, 2, NULL) RETURNING "Id" INTO v_b;

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_root, 1, 'PLAN1', v_start + interval '2 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 5, 'DETECTED', v_start + interval '64 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 6, 'STEER', v_start + interval '64 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 5, 'STOPPED', v_start + interval '88 seconds', 'Analyst', 0),
                                (v_tenant, v_root, 7, 'WRAP', v_start + interval '90 seconds', 'Analyst', 0);

                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES
                                (v_root, 'WritePlan', '{"steps": []}'::jsonb, 'Plan recorded for this turn.', 1, 12, v_start + interval '2 seconds'),
                                (v_root, 'SpawnAgent', '{"agentType": "web-researcher"}'::jsonb, 'Rule governance guidance generally asks for an owner for every rule.', 1, 22000, v_start + interval '34 seconds'),
                                (v_root, 'SpawnAgent', '{"agentType": "case-analyst"}'::jsonb, 'Cases are closed by an analyst once the outcome is recorded.', 1, 19000, v_start + interval '60 seconds');

                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES
                                (v_root, 1, 2300, 330, 0, 3, 4100, 600, v_start + interval '1 seconds'),
                                (v_root, 1, 4100, 120, 2300, 3, 2000, 410, v_start + interval '33 seconds'),
                                (v_root, 1, 5400, 140, 4100, 3, 2200, 420, v_start + interval '59 seconds'),
                                (v_root, 1, 6600, 150, 5400, 3, 2300, 430, v_start + interval '65 seconds'),
                                (v_root, 1, 7000, 210, 6600, 1, 2500, 440, v_start + interval '89 seconds'),
                                (v_a, 1, 2500, 260, 0, 1, 2900, 450, v_start + interval '35 seconds'),
                                (v_b, 1, 2600, 240, 0, 1, 2800, 430, v_start + interval '61 seconds');

                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate") VALUES (v_root, 30500, 18400, 1450, 0.0349, 0.0349, v_now);
                        END
                        $seed$
                        """.Replace("PLAN1", PlanJson1).Replace("DETECTED", Detected).Replace("STEER", Steer)
                .Replace("STOPPED", Stopped).Replace("WRAP", WrapUp).Replace("ASKTEXT", Ask));

            Execute.Sql(SeedAnchors.Done(nameof(SeedAskJoobyDriftDemonstration)));
        }

        public override void Down()
        {
        }

        private const string Ask = "Which fraud rules changed this week and who changed them";
        private const string Detected = """{"signals":["OffPlanSpawns","PlanStalled"],"action":"Steer","mode":"Enforce","modelCalls":"4","step":1}""";
        private const string Steer = """{"signals":["OffPlanSpawns","PlanStalled"],"window":4,"modelCalls":"4","step":1}""";
        private const string Stopped = """{"signals":["OffPlanSpawns","PlanStalled","NoNewEvidence"],"action":"Stop","mode":"Enforce","modelCalls":"8","step":1}""";
        private const string WrapUp = """{"reason":"Drift","digest":false}""";
        private const string PlanJson1 = """{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"List the rules that changed this week","status":"pending","specialist":"model-admin","stable":"model-admin","check":"The changed rules are listed"},{"number":2,"step":"Find who changed each of them","status":"pending","specialist":"model-admin","stable":"model-admin","check":"Each change has a named author"}],"changes":null}""";
    }
}
