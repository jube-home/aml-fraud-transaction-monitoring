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

    [Migration(2026112006100000)]
    public class SeedAskJoobyTurnHealthDemonstration : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                            v_tenant integer := pg_temp.seed_tenant();
                            v_start timestamp := date_trunc('second', now() at time zone 'utc') - interval '1800 seconds';
                            v_heavy integer;
                            v_extreme integer;
                            v_child integer;
                            i integer;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedAskJoobyTurnHealthDemonstration') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "Task" = 'ASKHEAVY') THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","SettingsStamp","LastActivityDate","HealthLevelId","HealthEffortId","PeakHealthLevelId","PeakHealthEffortId")
                            VALUES (v_tenant, NULL, 'general', 0, 'ASKHEAVY', 'RESULTHEAVY', 2, 74000, v_start, 'Analyst', 1, 'a41f09c2', v_start, 2, 2, 2, 2) RETURNING "Id" INTO v_heavy;

                            FOR i IN 1..7 LOOP
                                INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate")
                                VALUES (v_heavy, 'SearchRag', ('{"query": "adverse media screening list ' || i || '"}')::jsonb, 'Passage set ' || i || ' about how screening list ' || i || ' covers adverse media.', 1, 400, v_start + (i * interval '6 seconds'));
                            END LOOP;

                            FOR i IN 1..4 LOOP
                                INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate")
                                VALUES (v_heavy, 'RunSqlQuery', ('{"sql": "SELECT count(*) FROM \"SanctionsEntry\" WHERE \"ListId\" = ' || i || '"}')::jsonb, (i * 1180) || ' entries', 1, 150, v_start + interval '45 seconds' + (i * interval '4 seconds'));
                            END LOOP;

                            FOR i IN 1..9 LOOP
                                INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate")
                                VALUES (v_heavy, 1, 2000 + i * 900, 160, 1500 + i * 700, CASE WHEN i = 9 THEN 1 ELSE 3 END, 3000, 450, v_start + (i * interval '7 seconds'));
                            END LOOP;

                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate")
                            VALUES (v_heavy, 52200, 34000, 1440, 0.0291, 0.0291, v_now);

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","SettingsStamp","LastActivityDate","HealthLevelId","HealthEffortId","PeakHealthLevelId","PeakHealthEffortId")
                            VALUES (v_tenant, NULL, 'general', 0, 'ASKEXTREME', 'RESULTEXTREME', 2, 168000, v_start + interval '600 seconds', 'Analyst', 1, 'a41f09c2', v_start + interval '600 seconds', 2, 3, 2, 3) RETURNING "Id" INTO v_extreme;

                            FOR i IN 1..14 LOOP
                                INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate")
                                VALUES (v_extreme, 'SearchRag', ('{"query": "structuring typology variant ' || i || '"}')::jsonb, 'Passage set ' || i || ' about structuring typology variant ' || i || '.', 1, 420, v_start + interval '600 seconds' + (i * interval '5 seconds'));
                            END LOOP;

                            FOR i IN 1..9 LOOP
                                INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","SettingsStamp","PlanAlignmentId","PlanStepNumber")
                                VALUES (v_tenant, v_extreme, CASE WHEN i % 3 = 0 THEN 'web-researcher' WHEN i % 3 = 1 THEN 'case-analyst' ELSE 'model-admin' END, 1, 'Look into structuring angle number ' || i || '.', 'Angle ' || i || ' adds little beyond what the earlier angles reported.', 2, 9000, v_start + interval '680 seconds' + (i * interval '8 seconds'), 'Analyst', NULL, 0, NULL) RETURNING "Id" INTO v_child;

                                INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate")
                                VALUES (v_extreme, 'SpawnAgent', ('{"agentType": "case-analyst", "task": "Look into structuring angle number ' || i || '."}')::jsonb, 'Angle ' || i || ' adds little beyond what the earlier angles reported.', 1, 9000, v_start + interval '680 seconds' + (i * interval '8 seconds'));

                                INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate")
                                VALUES (v_child, 1, 2600, 240, 0, 1, 2800, 430, v_start + interval '681 seconds' + (i * interval '8 seconds'));
                            END LOOP;

                            FOR i IN 1..16 LOOP
                                INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate")
                                VALUES (v_extreme, 1, 2200 + i * 1500, 180, 1800 + i * 1300, CASE WHEN i = 16 THEN 1 ELSE 3 END, 3200, 460, v_start + interval '600 seconds' + (i * interval '9 seconds'));
                            END LOOP;

                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate")
                            VALUES (v_extreme, 241000, 190000, 5400, 0.1288, 0.1288, v_now);
                        END
                        $seed$
                        """.Replace("ASKHEAVY", AskHeavy).Replace("RESULTHEAVY", ResultHeavy)
                .Replace("ASKEXTREME", AskExtreme).Replace("RESULTEXTREME", ResultExtreme));

            Execute.Sql(SeedAnchors.Done(nameof(SeedAskJoobyTurnHealthDemonstration)));
        }

        public override void Down()
        {
        }

        private const string AskHeavy = "Compare how the screening lists describe adverse media coverage";
        private const string ResultHeavy = "Four screening lists were compared. Two cover adverse media in their entries, one only by reference to a published notice, and one not at all.";
        private const string AskExtreme = "Tell me everything the platform can say about structuring";
        private const string ResultExtreme = "Structuring is splitting a sum into smaller payments to stay under a reporting threshold. The platform detects it with velocity and threshold rules, and cases that match are routed to the case analyst workflow.";
    }
}
