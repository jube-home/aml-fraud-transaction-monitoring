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

namespace Jube.Migrations.Branches.DemonstrationSeed
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(2026112002100000)]
    public class SeedAskJoobyRoutingAndContextDemonstration : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);

            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                            v_tenant integer := pg_temp.seed_tenant();
                            v_start timestamp := date_trunc('second', now() at time zone 'utc') - interval '10800 seconds';
                            v_routing_a integer;
                            v_routing_b integer;
                            v_a integer;
                            v_b integer;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedAskJoobyRoutingAndContextDemonstration') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "CreatedUser" = 'Analyst'
                                          AND "Task" = 'ASKB') THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyRouting" ("TenantRegistryId", "Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues", "DurationMs", "CreatedDate", "CreatedUser")
                            VALUES (v_tenant, 'ASKA', 2, 'model-risk', 0.91, 1, 1, 38, v_start, 'Analyst') RETURNING "Id" INTO v_routing_a;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'model-risk', 0, 'ASKA', 'The classifier leans mostly on payment velocity and device age.', 2, 21000, v_start, 'Analyst', 1, v_routing_a, 'a41f09c2', v_start) RETURNING "Id" INTO v_a;

                            INSERT INTO "AskJoobyRouting" ("TenantRegistryId", "Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues", "DurationMs", "CreatedDate", "CreatedUser")
                            VALUES (v_tenant, 'ASKB', 7, 'model-risk', 0.21, 1, 1, 36, v_start + interval '600 seconds', 'Analyst') RETURNING "Id" INTO v_routing_b;

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","AskJoobyRoutingId","SettingsStamp","LastActivityDate")
                            VALUES (v_tenant, NULL, 'model-risk', 0, 'ASKB', 'For the card model the same two variables lead, in the other order.', 2, 17000, v_start + interval '600 seconds', 'Analyst', 1, v_routing_b, 'a41f09c2', v_start + interval '600 seconds') RETURNING "Id" INTO v_b;

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_a, 14, 'FAILED', v_start + interval '82 seconds', 'Analyst', 0),
                                (v_tenant, v_b, 15, 'DONE', v_start + interval '640 seconds', 'Analyst', 0);

                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES
                                (v_a, 1, 3100, 260, 0, 1, 4200, 500, v_start + interval '2 seconds'),
                                (v_b, 1, 3400, 180, 2900, 1, 3300, 420, v_start + interval '602 seconds');

                            INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId","InputTokens","CachedInputTokens","OutputTokens","ChatCost","TotalCost","CreatedDate") VALUES
                                (v_a, 3100, 0, 260, 0.0021, 0.0021, v_now),
                                (v_b, 3400, 2900, 180, 0.0011, 0.0011, v_now);
                        END
                        $seed$
                        """.Replace("ASKA", AskA).Replace("ASKB", AskB).Replace("FAILED", Failed).Replace("DONE", Done));

            Execute.Sql(SeedAnchors.Done(nameof(SeedAskJoobyRoutingAndContextDemonstration)));
        }

        public override void Down()
        {
        }

        private const string AskA = "Why did the fraud classifier score the large card payment so highly?";
        private const string AskB = "Yes do the same for the card model";
        private const string Failed = """{"reason":"Timeout","messages":58,"timeoutSeconds":60}""";
        private const string Done = """{"messages":64,"kept":6,"beforeCharacters":71200,"afterCharacters":2300,"structured":true}""";
    }
}