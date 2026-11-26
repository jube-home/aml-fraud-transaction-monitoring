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

    [Migration(2026112004100000)]
    public class SeedAskJoobyRelevanceDemonstration : Migration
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
                            v_conversation integer;
                            v_message integer;
                            v_a integer;
                            v_b integer;
                            v_c integer;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedAskJoobyRelevanceDemonstration') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "Task" = 'ASKA') THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyConversation" ("TenantRegistryId","Guid","Title","CreatedDate","CreatedUser","UpdatedDate","UpdatedUser","Deleted","Version")
                            VALUES (v_tenant, pg_temp.seed_guid('AskJoobyConversation', 'Highest model risk this quarter'), 'Highest model risk this quarter', v_start, 'Administrator', v_start + interval '70 seconds', 'Administrator', 0, 1)
                            RETURNING "Id" INTO v_conversation;

                            INSERT INTO "AskJoobyRun" ("AskJoobyConversationId","TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","SettingsStamp","LastActivityDate","HealthFlags")
                            VALUES (v_conversation, v_tenant, NULL, 'general', 0, 'ASKA', 'RESULTA', 2, 61000, v_start, 'Administrator', 1, 'a41f09c2', v_start, 12288) RETURNING "Id" INTO v_a;

                            INSERT INTO "AskJoobyMessage" ("AskJoobyConversationId","RoleId","Content","CreatedDate","EntryTypeId","Detail") VALUES
                                (v_conversation, 1, 'ASKA', v_start, 1, NULL);

                            INSERT INTO "AskJoobyMessage" ("AskJoobyConversationId","RoleId","Content","CreatedDate","EntryTypeId","Detail","AskJoobyRunId")
                            VALUES (v_conversation, 2, 'RESULTA', v_start + interval '62 seconds', 1, NULL, v_a) RETURNING "Id" INTO v_message;

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_a, 1, 'PLANA', v_start + interval '2 seconds', 'Administrator', 0),
                                (v_tenant, v_a, 16, '{"addresses":"Partial","unaddressedSteps":[3],"hadPlan":true}', v_start + interval '66 seconds', 'Administrator', 0),
                                (v_tenant, v_a, 13, '{"messageId":MSG,"label":"NotWhatIAsked"}'::text, v_start + interval '300 seconds', 'Administrator', 0);

                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES
                                (v_a, 1, 2300, 330, 0, 3, 4100, 600, v_start + interval '1 seconds'),
                                (v_a, 1, 4100, 420, 2300, 1, 5200, 610, v_start + interval '58 seconds');

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","SettingsStamp","LastActivityDate","HealthFlags","ResumePlanJson","ResumeDigest")
                            VALUES (v_tenant, NULL, 'general', 0, 'ASKB', 'I had summarised two of the three outcome groups when the time limit was reached. Ask me to continue and I will pick up from the third.', 2, 600000, v_start + interval '900 seconds', 'Analyst', 4, 'a41f09c2', v_start + interval '900 seconds', 32, 'PLANB', 'DIGESTB') RETURNING "Id" INTO v_b;

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_b, 1, 'PLANB', v_start + interval '902 seconds', 'Analyst', 0),
                                (v_tenant, v_b, 7, '{"reason":"WallClock","digest":false}', v_start + interval '1498 seconds', 'Analyst', 0);

                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES
                                (v_b, 1, 2400, 300, 0, 3, 4000, 600, v_start + interval '901 seconds'),
                                (v_b, 1, 9000, 520, 2400, 1, 7000, 640, v_start + interval '1497 seconds');

                            INSERT INTO "AskJoobyRun" ("TenantRegistryId","ParentAskJoobyRunId","AgentType","Depth","Task","Result","StatusId","DurationMs","CreatedDate","CreatedUser","StopReasonId","SettingsStamp","LastActivityDate","ResumeFromRunId")
                            VALUES (v_tenant, NULL, 'general', 0, 'Continue', 'All three outcome groups are now summarised: 212 alerts were closed as false positives, 41 were escalated and 9 are still open.', 2, 48000, v_start + interval '1800 seconds', 'Analyst', 1, 'a41f09c2', v_start + interval '1800 seconds', v_b) RETURNING "Id" INTO v_c;

                            INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId","AskJoobyRunId","KindId","DetailJson","CreatedDate","CreatedUser","Deleted") VALUES
                                (v_tenant, v_c, 12, 'RESUMEC', v_start + interval '1801 seconds', 'Analyst', 0);

                            INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId","ModelTypeId","InputTokens","OutputTokens","CachedInputTokens","FinishReasonId","DurationMs","FirstChunkMs","CreatedDate") VALUES
                                (v_c, 1, 3100, 350, 0, 1, 4600, 600, v_start + interval '1802 seconds');
                        END
                        $seed$
                        """.Replace("PLANA", PlanA).Replace("PLANB", PlanB).Replace("DIGESTB", DigestB)
                .Replace("RESUMEC", ResumeC).Replace("ASKA", AskA).Replace("RESULTA", ResultA)
                .Replace("ASKB", AskB).Replace("MSG", "' || v_message || '").Replace("RUNB", "' || v_b || '"));

            Execute.Sql(SeedAnchors.Done(nameof(SeedAskJoobyRelevanceDemonstration)));
        }

        public override void Down()
        {
        }

        private const string AskA = "Which tenants had the highest model risk this quarter and what drove it";
        private const string ResultA = "Two tenants had the highest model risk this quarter, both in the retail segment, and the score for each rose after the scoring model was retrained in the second week.\n\nA note on the above -- a check of the reply against the question found that it addresses only part of what was asked. Steps of the plan that the reply does not address: 3. Say what drove the change in each. This is a judgement about relevance, not a finding that anything stated is wrong. Say so if the answer is not what you needed, and ask for the missing part.";
        private const string AskB = "Summarise every alert raised on the large transfer rule last month and group them by outcome";
        private const string DigestB = "- RunSqlQuery({\"sql\":\"SELECT outcome, count(*) FROM alerts ...\"}) returned: closed false positive 212; escalated 41; open 9\n- case-analyst reported: Closed and escalated groups are summarised with their reasons.";
        private const string ResumeC = """{"fromRunId":RUNB,"stopReason":"WallClock","planSteps":3,"digestCharacters":233,"viaPhrase":false}""";
        private const string PlanA = """{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Rank the tenants by model risk this quarter","status":"pending","specialist":null,"stable":null,"check":"A ranked list is returned"},{"number":2,"step":"Pick the two highest","status":"pending","specialist":null,"stable":null,"check":"Two tenants are named"},{"number":3,"step":"Say what drove the change in each","status":"pending","specialist":null,"stable":null,"check":"A driver is named for each"}],"changes":null}""";
        private const string PlanB = """{"revision":2,"reason":null,"steps":[{"number":1,"step":"Count the alerts by outcome","status":"done","specialist":null,"stable":null,"check":"A count per outcome is returned"},{"number":2,"step":"Summarise the closed and escalated groups","status":"done","specialist":null,"stable":null,"check":"A summary for each group is written"},{"number":3,"step":"Summarise the open group","status":"in_progress","specialist":null,"stable":null,"check":"A summary for the open group is written"}]}""";
    }
}
