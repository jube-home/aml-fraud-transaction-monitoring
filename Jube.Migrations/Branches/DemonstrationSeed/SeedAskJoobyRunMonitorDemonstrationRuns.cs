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

    [Migration(2026111910000000)]
    public class SeedAskJoobyRunMonitorDemonstrationRuns : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                            v_tenant integer := pg_temp.seed_tenant();
                            v_routing integer;
                            v_new integer;
                            v_ids integer[] := ARRAY[]::integer[];
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedAskJoobyRunMonitorDemonstrationRuns') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "CreatedUser" = 'Analyst'
                                          AND "Task" = 'Which cases need attention this week?') THEN
                                RETURN;
                            END IF;


                            INSERT INTO "AskJoobyRouting" ("TenantRegistryId", "Task", "Stage", "AgentType", "Score", "DurationMs", "CreatedDate", "CreatedUser")
                            VALUES (v_tenant, 'Which cases need attention this week?', 2, 'general', 0.86, 41, v_now - interval '7800 seconds', 'Analyst') RETURNING "Id" INTO v_routing;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'Which cases need attention this week?', 'The open cases are grouped below. The model drift check was not reached before the time limit.', 2, 612000, v_now - interval '7800 seconds', 'Analyst', 4, v_routing, 'a41f09c2', v_now - interval '7800 seconds') RETURNING "Id" INTO v_new;
                            v_ids[368] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, v_ids[368], 'case-analyst', 1, 'Count the open cases and group them by workflow, then chart the weekly trend.', 'Open cases per workflow reported with a weekly trend.', 2, 168000, v_now - interval '7792 seconds', 'Analyst', NULL, NULL, NULL, v_now - interval '7792 seconds') RETURNING "Id" INTO v_new;
                            v_ids[369] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, v_ids[369], 'case-analyst-summary-statistics', 2, 'Count the open cases grouped by workflow.', 'Forty one open cases across three workflows.', 2, 52000, v_now - interval '7790 seconds', 'Analyst', NULL, NULL, NULL, v_now - interval '7790 seconds') RETURNING "Id" INTO v_new;
                            v_ids[370] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, v_ids[369], 'case-analyst-trend', 2, 'Chart new cases per day for the last seven days.', 'New cases rose from six to fourteen a day.', 2, 71000, v_now - interval '7730 seconds', 'Analyst', NULL, NULL, NULL, v_now - interval '7730 seconds') RETURNING "Id" INTO v_new;
                            v_ids[371] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, v_ids[368], 'web-researcher', 1, 'Look up current structuring typologies.', 'Structuring is often shown as many deposits just under a reporting threshold.', 2, 95000, v_now - interval '7590 seconds', 'Analyst', NULL, NULL, NULL, v_now - interval '7590 seconds') RETURNING "Id" INTO v_new;
                            v_ids[372] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'How many rules does the fraud model have?', 'The Fraud Score model has 18 rules, 15 of them active.', 2, 8400, v_now - interval '3300 seconds', 'Analyst', 1, NULL, 'a41f09c2', v_now - interval '3300 seconds') RETURNING "Id" INTO v_new;
                            v_ids[373] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'List every variable of the fraud model with its type.', 'Eighteen variables were listed.', 2, 41000, v_now - interval '10800 seconds', 'Supervisor', 1, NULL, 'a41f09c2', v_now - interval '10800 seconds') RETURNING "Id" INTO v_new;
                            v_ids[374] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'Explain why transaction 90412 was held and who can release it.', NULL, 1, NULL, v_now - interval '95 seconds', 'Supervisor', NULL, NULL, 'a41f09c2', v_now) RETURNING "Id" INTO v_new;
                            v_ids[375] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'Draft a summary of last month''s false positives for the board.', 'Stopped before an answer was written.', 4, 22000, v_now - interval '14400 seconds', 'Analyst', 14, NULL, '9d03be71', v_now - interval '14400 seconds') RETURNING "Id" INTO v_new;
                            v_ids[376] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'Compare the three fraud models on precision.', NULL, 3, 15000, v_now - interval '18000 seconds', 'Analyst', 13, NULL, '9d03be71', v_now - interval '18000 seconds') RETURNING "Id" INTO v_new;
                            v_ids[377] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'general', 0, 'Why did the sanctions screening score drop yesterday?', 'The score dropped because a list refresh removed 212 entries.', 2, 52000, v_now - interval '21600 seconds', 'Reviewer', 1, NULL, '9d03be71', v_now - interval '21600 seconds') RETURNING "Id" INTO v_new;
                            v_ids[378] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate","StopRequestedDate","StopRequestedUser","HealthFlags")
                            VALUES (v_tenant, NULL, 'general', 0, 'Which transactions were held for payment review today?', 'Stopped on request. Fourteen transactions had been held for review so far; the release rules for them were not checked.', 2, 31000, v_now - interval '2700 seconds', 'Supervisor', 15, NULL, 'a41f09c2', v_now - interval '2700 seconds', v_now - interval '2700 seconds' + interval '20 seconds', 'Supervisor', 512) RETURNING "Id" INTO v_new;
                            v_ids[379] := v_new;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate","HealthFlags")
                            VALUES (v_tenant, NULL, 'general', 0, 'Summarise the open cases for the Berlin team.', 'Nine cases are open for the Berlin team, three of them older than a week.', 2, 24000, v_now - interval '4200 seconds', 'Analyst', 1, NULL, 'a41f09c2', v_now - interval '4200 seconds', 256) RETURNING "Id" INTO v_new;
                            v_ids[380] := v_new;

                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[368], 'WritePlan', '{"steps": [{"step": "Count the open cases by workflow", "check": "A count per workflow is returned", "specialist": "case-analyst-summary-statistics"}, {"step": "Look at how new cases trend over the week", "check": "A daily series is returned", "specialist": "case-analyst-trend"}, {"step": "Check the fraud model for drift", "check": "A drift figure is returned", "specialist": "advanced-analytics-model-inspector"}]}'::jsonb, 'Plan recorded for this turn. Carry it out in order, and check each step before the next.', 1, 12, v_now - interval '7798 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[368], 'SearchRag', '{"query": "cases needing attention this week"}'::jsonb, 'Three documentation passages were returned.', 1, 380, v_now - interval '7796 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[368], 'SpawnAgent', '{"task": "Count the open cases and group them by workflow, then chart the weekly trend.", "agentType": "case-analyst"}'::jsonb, 'The open cases per workflow were reported.', 1, 168000, v_now - interval '7792 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[368], 'SearchRag', '{"query": "structuring typologies"}'::jsonb, 'Two documentation passages were returned.', 1, 410, v_now - interval '7600 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[368], 'SpawnAgent', '{"task": "Look up current structuring typologies.", "agentType": "web-researcher"}'::jsonb, 'A short summary was returned.', 1, 95000, v_now - interval '7590 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[370], 'RunSqlQuery', '{"sql": "SELECT 1"}'::jsonb, '41 rows', 1, 230, v_now - interval '7785 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[371], 'RunSqlQuery', '{"sql": "SELECT 2"}'::jsonb, '7 rows', 1, 310, v_now - interval '7725 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[372], 'WebSearch', '{"query": "structuring typologies aml"}'::jsonb, '5 results', 1, 1900, v_now - interval '7585 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[373], 'RunSqlQuery', '{"sql": "SELECT count(*) FROM \"EntityAnalysisModelRule\""}'::jsonb, '18', 1, 120, v_now - interval '3297 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[374], 'RunSqlQuery', '{"sql": "SELECT \"Name\" FROM \"EntityAnalysisModelRequestXPath\""}'::jsonb, 'relation is not queryable', 2, 90, v_now - interval '10797 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[374], 'RunSqlQuery', '{"sql": "SELECT \"Name\" FROM \"EntityAnalysisModelRequestXPath\""}'::jsonb, 'relation is not queryable', 2, 90, v_now - interval '10791 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[374], 'RunSqlQuery', '{"sql": "SELECT \"Name\" FROM \"EntityAnalysisModelRequestXPath\""}'::jsonb, 'relation is not queryable', 2, 90, v_now - interval '10785 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[375], 'SearchRag', '{"query": "payment hold release"}'::jsonb, 'Two passages were returned.', 1, 410, v_now - interval '90 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[375], 'RunSqlQuery', '{"sql": "SELECT 3"}'::jsonb, NULL, 3, NULL, v_now - interval '20 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[379], 'SearchRag', '{"query": "payment hold review"}'::jsonb, 'Two passages were returned.', 1, 390, v_now - interval '2697 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[379], 'RunSqlQuery', '{"sql": "SELECT count(*) FROM \"CaseWorkflowStatus\""}'::jsonb, '14', 1, 110, v_now - interval '2691 seconds');
                            INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId","ToolName","Arguments","Result","StatusId","DurationMs","CreatedDate") VALUES (v_ids[380], 'RunSqlQuery', '{"sql": "SELECT 5"}'::jsonb, '9 rows', 1, 140, v_now - interval '4196 seconds');

                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[368], 1, 2100, 310, 0, 3, 4200, 600, v_now - interval '7799 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[368], 1, 3400, 120, 1900, 3, 2100, 420, v_now - interval '7794 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[368], 1, 5200, 180, 3800, 3, 2600, 500, v_now - interval '7605 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[368], 1, 6100, 90, 4300, 1, 1900, 380, v_now - interval '7200 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[369], 1, 2900, 260, 0, 3, 3300, 540, v_now - interval '7791 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[370], 1, 3100, 200, 1500, 1, 2500, 400, v_now - interval '7788 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[371], 1, 3300, 240, 1700, 1, 2800, 420, v_now - interval '7728 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[372], 1, 2400, 300, 0, 1, 3000, 450, v_now - interval '7588 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[373], 1, 1800, 90, 0, 3, 1500, 300, v_now - interval '3299 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[373], 1, 2000, 60, 1500, 1, 1200, 280, v_now - interval '3296 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[374], 1, 2200, 120, 0, 3, 1500, 300, v_now - interval '10798 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[374], 1, 2900, 110, 2100, 3, 1400, 300, v_now - interval '10792 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[374], 1, 3600, 100, 2600, 3, 1300, 300, v_now - interval '10786 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[374], 1, 4200, 260, 3100, 2, 5200, 300, v_now - interval '10770 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[375], 1, 1900, 110, 0, 3, 1700, 320, v_now - interval '92 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[375], 1, 3100, 95, 1800, 3, 1600, 310, v_now - interval '60 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[376], 1, 2000, 80, 0, 3, 1500, 300, v_now - interval '14398 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[377], 1, 2100, 0, 0, 2, 1800, 300, v_now - interval '17998 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[378], 1, 4200, 310, 2000, 1, 5200, 300, v_now - interval '21570 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[379], 1, 2100, 90, 0, 3, 1500, 300, v_now - interval '2698 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[379], 1, 2600, 120, 1900, 1, 1900, 320, v_now - interval '2680 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[380], 1, 1900, 80, 0, 3, 1400, 300, v_now - interval '4198 seconds');
                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES (v_ids[380], 1, 2500, 110, 1700, 1, 1700, 310, v_now - interval '4188 seconds');

                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate") VALUES (v_ids[368], 28500, 11500, 1400, 0.0412, 0.0412, v_now);
                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate") VALUES (v_ids[373], 3800, 1500, 150, 0.0021, 0.0021, v_now);
                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate") VALUES (v_ids[374], 12900, 7800, 590, 0.0098, 0.0098, v_now);

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_ids[379], 8, '{"outcome":"graceful","by":"Supervisor"}', v_now - interval '2680 seconds', 'Supervisor', 0),
                                (v_tenant, v_ids[379], 7, '{"reason":"UserStopped","digest":false}', v_now - interval '2676 seconds', 'Supervisor', 0),
                                (v_tenant, v_ids[380], 9, '{"by":"Administrator","characters":"43"}', v_now - interval '4194 seconds', 'Administrator', 0);
                        END
                        $seed$
                        """);

            Execute.Sql(SeedAnchors.Done(nameof(SeedAskJoobyRunMonitorDemonstrationRuns)));
        }

        public override void Down()
        {
        }
    }
}
