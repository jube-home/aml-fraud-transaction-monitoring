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

using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Service.Process.Library
{
    public sealed class AskJoobyHealthReviewSeeder(DbContext dbContext)
    {
        public const string WaitingSeedKey = "process.platform-health-review.waiting.r1";
        public const string CompletedSeedKey = "process.platform-health-review.completed.r1";
        public const string WaitingDedupKey = "seed:askjooby-health-review:waiting";
        public const string CompletedDedupKey = "seed:askjooby-health-review:completed";
        public const string WaitingCase = "SMK-CL-ALL-OPEN-01";
        public const string CompletedCase = "SMK-CL-ALL-DONE-01";

        private const string Seed = """
                        DO $walk$
                        DECLARE
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                            v_tenant integer;
                            v_version integer;
                            v_conversation integer;
                            v_run integer;
                            v_instance bigint;
                            v_case integer;
                        BEGIN
                            SELECT p."TenantRegistryId", p."AskJoobyConversationId" INTO v_tenant, v_conversation
                            FROM "AskJoobySeedProvenance" p WHERE p."SeedKey" = {seedKey} AND p."Deleted" = 0 LIMIT 1;

                            IF v_conversation IS NULL THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "ProcessInstance" WHERE "TenantRegistryId" = v_tenant AND "DedupKey" = {dedupKey}) THEN
                                RETURN;
                            END IF;

                            SELECT c."Id" INTO v_case FROM "Case" c WHERE c."CaseKeyValue" = {caseKey} ORDER BY c."Id" LIMIT 1;

                            SELECT v."Id" INTO v_version FROM "ProcessDefinitionVersion" v
                            JOIN "ProcessDefinition" d ON d."Id" = v."ProcessDefinitionId"
                            WHERE v."Deleted" = 0 AND d."Deleted" = 0 AND d."TenantRegistryId" = v_tenant AND d."DefinitionKey" = 'platform-health-review'
                            ORDER BY v."VersionNumber" DESC LIMIT 1;

                            IF v_case IS NULL OR v_version IS NULL THEN
                                RETURN;
                            END IF;

                            SELECT r."Id" INTO v_run FROM "AskJoobyRun" r
                            WHERE r."AskJoobyConversationId" = v_conversation AND r."ParentAskJoobyRunId" IS NULL ORDER BY r."Id" LIMIT 1;

                            INSERT INTO "ProcessInstance" ("Guid", "TenantRegistryId", "DefinitionKey", "DefinitionVersionId", "BusinessKey", "DedupKey", "EngineInstanceId",
                                "StartedUser", "RunAsUser", "CreatedDate", "StateId", "EndedDate", "EndedUser", "EndedNote", "CurrentStepKey", "CurrentStepName", "WaitingOnKindId",
                                "WaitingOnName", "WaitingSince", "Overdue", "HasIncident", "LastChangeDate", "Outcome", "StartedVia")
                            VALUES ({guid}::uuid, v_tenant, 'platform-health-review', v_version, {caseKey}, {dedupKey}, NULL,
                                'Administrator', 'Administrator', v_now - interval '40 minutes', {state}, {ended}, {endedUser}, {endedNote}, {stepKey}, {stepName}, {waitKind},
                                {waitName}, {waitSince}, false, false, v_now - interval '30 minutes', {outcome}, 'seed')
                            RETURNING "Id" INTO v_instance;

                            UPDATE "AskJoobyRun" SET "ProcessInstanceId" = v_instance WHERE "Id" = v_run AND "ProcessInstanceId" IS NULL;
                        END
                        $walk$;
                        """;

        public async Task SeedAsync(CancellationToken token = default)
        {
            await dbContext.ExecuteAsync(For(WaitingSeedKey, WaitingDedupKey, WaitingCase,
                "0b6f1d6e-5a1c-5c2e-9e0a-7a2d6f8f1a01", "1", "NULL", "NULL", "NULL", "'review'",
                "'Review the platform summary'", "1", "'Administrator'", "v_now - interval '30 minutes'", "NULL"), token)
                .ConfigureAwait(false);

            await dbContext.ExecuteAsync(For(CompletedSeedKey, CompletedDedupKey, CompletedCase,
                "0b6f1d6e-5a1c-5c2e-9e0a-7a2d6f8f1a02", "2", "v_now - interval '30 minutes'", "'engine'",
                "'Ended by the seed as the recorded outcome of the turn'", "NULL", "NULL", "NULL", "NULL", "NULL",
                "'No action needed'"), token).ConfigureAwait(false);
        }

        private static string For(string seedKey, string dedupKey, string caseKey, string guid, string state,
            string ended, string endedUser, string endedNote, string stepKey, string stepName, string waitKind,
            string waitName, string waitSince, string outcome)
        {
            return Seed.Replace("{seedKey}", Literal(seedKey)).Replace("{dedupKey}", Literal(dedupKey))
                .Replace("{caseKey}", Literal(caseKey)).Replace("{guid}", Literal(guid)).Replace("{state}", state)
                .Replace("{ended}", ended).Replace("{endedUser}", endedUser).Replace("{endedNote}", endedNote)
                .Replace("{stepKey}", stepKey).Replace("{stepName}", stepName).Replace("{waitKind}", waitKind)
                .Replace("{waitName}", waitName).Replace("{waitSince}", waitSince).Replace("{outcome}", outcome);
        }

        private static string Literal(string value)
        {
            return $"'{value.Replace("'", "''")}'";
        }
    }
}
