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
using Jube.Data.Query.ExecuteSeedQuery;
using Jube.Data.Seeding;

namespace Jube.Service.Process.Library
{
    public sealed class ProcessDemonstrationSeeder(DbContext dbContext)
    {
        private const string CasesSeedName = "ProcessDemonstrationSeeder.Cases";
        private const string OffersSeedName = "ProcessDemonstrationSeeder.Offers";
        private const string StartFormSeedName = "ProcessDemonstrationSeeder.StartForm";
        private const string EventsSeedName = "ProcessDemonstrationSeeder.Events";

        private const string Seed = """
                                    DO $seed$
                                    DECLARE
                                        v_model integer;
                                        v_model_guid uuid;
                                        v_workflow uuid;
                                        v_workflow_id integer;
                                        v_open uuid;
                                        v_closed uuid;
                                        v_rule_id integer;
                                        v_rule_guid uuid;
                                        v_now timestamp := date_trunc('minute', now() at time zone 'utc');
                                    BEGIN
                                        IF pg_temp.seed_skip({seedKey}) THEN
                                            RETURN;
                                        END IF;

                                        v_model := pg_temp.seed_model_id();
                                        v_model_guid := pg_temp.seed_model_guid();

                                        IF EXISTS (SELECT 1 FROM "Case" WHERE "CaseKeyValue" LIKE 'PRC-%' LIMIT 1) THEN
                                            RETURN;
                                        END IF;

                                        v_workflow_id := pg_temp.seed_workflow_id();
                                        v_workflow := pg_temp.seed_workflow_guid();
                                        v_open := pg_temp.seed_status_guid('Restricted');
                                        v_closed := pg_temp.seed_status_guid('Reported');

                                        SELECT r."Id", r."Guid" INTO v_rule_id, v_rule_guid FROM "EntityAnalysisModelActivationRule" r
                                        WHERE r."EntityAnalysisModelId" = v_model AND r."Name" = 'StructuringBroad' AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

                                        IF v_workflow IS NULL OR v_open IS NULL OR v_closed IS NULL OR v_rule_id IS NULL THEN
                                            PERFORM pg_temp.seed_not_applied({seedKey}, 'The example workflow, its Restricted or Reported status, or the StructuringBroad rule could not be resolved.');
                                            RETURN;
                                        END IF;

                                        CREATE TEMP TABLE prc ON COMMIT DROP AS
                                        SELECT k.kv, k.is_closed, md5('jube-seed:Archive:' || k.kv)::uuid AS guid, v_now - interval '3 hours' AS created, v_now - interval '10 minutes' AS closed_at, 4800 + k.n * 250 AS amount, k.n
                                        FROM (VALUES ('PRC-CLOSE-1', false, 1), ('PRC-CLOSE-2', false, 2), ('PRC-CLOSE-3', false, 3), ('PRC-CLOSE-4', false, 4),
                                                     ('PRC-REOPEN-1', true, 5), ('PRC-REOPEN-2', true, 6)) AS k(kv, is_closed, n);

                                        ALTER TABLE prc ADD COLUMN ajson jsonb;

                                        UPDATE prc p SET ajson = jsonb_build_object(
                                            'payload', jsonb_build_object('TxnId', 'PRC-TXN-' || p.n, 'TxnDateTime', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS'), 'AccountId', p.kv, 'CurrencyAmount', p.amount, 'AmountEUR', p.amount, 'Currency', 'EUR',
                                                'BillingCountry', 'GB', 'ChannelId', 'Transfer', 'ResponseCode', '0', 'AccountLatitude', 51.5074, 'AccountLongitude', -0.1278),
                                            'tag', '[]'::jsonb, 'activation', jsonb_build_object('StructuringBroad', jsonb_build_object('visible', true, 'forced', false)), 'shadowActivation', '{}'::jsonb, 'abstraction', '{}'::jsonb, 'ttlCounter', '{}'::jsonb,
                                            'responseElevation', jsonb_build_object('value', 2, 'name', 'Level 2', 'createdDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"')),
                                            'prevailingEntityAnalysisModelActivationRuleName', 'StructuringBroad', 'entityAnalysisModelActivationRuleCount', 1, 'entityAnalysisModelGuid', v_model_guid::text,
                                            'entityAnalysisModelName', pg_temp.seed_model_name(), 'entityAnalysisModelInstanceEntryGuid', p.guid::text,
                                            'createdDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"'), 'referenceDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"'), 'createCase', true);

                                        INSERT INTO "Archive" ("Json", "EntityAnalysisModelInstanceEntryGuid", "EntryKeyValue", "ResponseElevation", "EntityAnalysisModelActivationRuleId", "EntityAnalysisModelId", "ActivationRuleCount", "CreatedDate", "ReferenceDate", "Version")
                                        SELECT p.ajson, p.guid, 'PRC-TXN-' || p.n, 2, v_rule_id, v_model, 1, p.created, p.created, 1 FROM prc p;

                                        INSERT INTO "ArchiveKey" ("ProcessingTypeId", "Key", "KeyValueString", "KeyValueFloat", "EntityAnalysisModelInstanceEntryGuid", "Version")
                                        SELECT 1, k.key, k.sv, k.fv, p.guid, 1 FROM prc p CROSS JOIN LATERAL (VALUES ('AccountId', p.kv, NULL::double precision), ('AmountEUR', NULL, p.amount::double precision), ('BillingCountry', 'GB', NULL)) AS k(key, sv, fv);

                                        INSERT INTO "Case" ("EntityAnalysisModelInstanceEntryGuid", "CaseWorkflowGuid", "CaseWorkflowStatusGuid", "CreatedDate", "Locked", "ClosedStatusId", "ClosedDate", "ClosedUser", "CaseKey", "CaseKeyValue", "Diary", "DiaryTypeId", "Rating",
                                            "Json", "LastClosedStatus", "EntityAnalysisModelActivationRuleGuid", "QaSampleStatusId", "RiskLaneId", "RiskPriority", "RiskLikelihoodProbability", "RiskNextDeadlineDate", "RiskValue", "RiskSequence", "RiskCheckedDate",
                                            "ClosedReasonId", "ClosedReasonNote", "LegalHold")
                                        SELECT p.guid, v_workflow, CASE WHEN p.is_closed THEN v_closed ELSE v_open END, p.created, 0, CASE WHEN p.is_closed THEN 3 ELSE 0 END, CASE WHEN p.is_closed THEN p.closed_at END,
                                               CASE WHEN p.is_closed THEN 'Administrator' END, 'AccountId', p.kv, 0, 1, 0, p.ajson, CASE WHEN p.is_closed THEN 3 ELSE 0 END, v_rule_guid, CASE WHEN p.is_closed THEN 1 ELSE 0 END,
                                               4, 50, 0.3, CASE WHEN p.is_closed THEN NULL ELSE p.created + interval '480 minutes' END, p.amount::double precision, 1, v_now + interval '10 years',
                                               CASE WHEN p.is_closed THEN 1 END, CASE WHEN p.is_closed THEN 'Closed for the demonstration of reopening a case.' END, 0
                                        FROM prc p;

                                        INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "After", "CreatedUser", "CreatedDate", "CaseKey", "CaseKeyValue", "CaseId")
                                        SELECT e.t, NULL, CASE WHEN e.t = 5 THEN to_char(p.closed_at, 'YYYY-MM-DD"T"HH24:MI:SS"Z"') END, 'Administrator', e.at, 'AccountId', p.kv, c."Id"
                                        FROM prc p JOIN "Case" c ON c."EntityAnalysisModelInstanceEntryGuid" = p.guid AND c."CaseWorkflowGuid" = v_workflow
                                        CROSS JOIN LATERAL (VALUES (4, p.created + interval '20 minutes', true), (5, p.closed_at, p.is_closed)) AS e(t, at, applies) WHERE e.applies;

                                        INSERT INTO "CaseStatusTransition" ("CaseId", "CaseWorkflowGuid", "CaseWorkflowStatusGuid", "PreviousCaseWorkflowStatusGuid", "EnterReasonId", "EnteredDate", "EnteredUser", "ExitReasonId", "ExitedDate", "ExitedUser", "DurationSeconds")
                                        SELECT c."Id", v_workflow, CASE WHEN p.is_closed THEN v_closed ELSE v_open END, NULL, 1, p.created, 'Automation', NULL, NULL, NULL, NULL
                                        FROM prc p JOIN "Case" c ON c."EntityAnalysisModelInstanceEntryGuid" = p.guid AND c."CaseWorkflowGuid" = v_workflow;
                                    END
                                    $seed$;
                                    """;

        private const string Offers = """
                                      DO $offers$
                                      DECLARE
                                          v_tenant integer;
                                          v_workflow uuid;
                                          v_restricted uuid;
                                          v_first uuid;
                                      BEGIN
                                          IF pg_temp.seed_skip({seedKey}) THEN
                                              RETURN;
                                          END IF;

                                          v_tenant := pg_temp.seed_tenant();

                                          IF EXISTS (SELECT 1 FROM "ProcessOffer" WHERE "TenantRegistryId" = v_tenant AND "Deleted" = 0) THEN
                                              RETURN;
                                          END IF;

                                          v_workflow := pg_temp.seed_workflow_guid();

                                          IF v_workflow IS NULL THEN
                                              PERFORM pg_temp.seed_not_applied({seedKey}, 'The example workflow could not be resolved.');
                                              RETURN;
                                          END IF;

                                          v_restricted := pg_temp.seed_status_guid('Restricted');
                                          v_first := pg_temp.seed_status_guid('First Line Review');

                                          INSERT INTO "ProcessOffer" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey", "SortOrder", "CreatedUser", "CreatedDate")
                                          SELECT pg_temp.seed_guid('ProcessOffer', o.key || '/' || o.kind::text || '/' || o.entity::text), v_tenant, o.kind, o.entity, o.key, o.sort, 'Administrator', now() at time zone 'utc'
                                          FROM (VALUES (3::smallint, v_restricted, 'request-information', 0), (3::smallint, v_restricted, 'escalate-on-breach', 1),
                                                       (3::smallint, v_first, 'request-information', 0), (4::smallint, v_workflow, 'request-information', 0)) AS o(kind, entity, key, sort)
                                          WHERE o.entity IS NOT NULL
                                          ON CONFLICT DO NOTHING;
                                      END
                                      $offers$;
                                      """;

        private const string StartForm = """
                                         DO $startform$
                                         DECLARE
                                             v_tenant integer;
                                             v_workflow_id integer;
                                             v_workflow uuid;
                                             v_form uuid := {formGuid}::uuid;
                                             v_now timestamp := now() at time zone 'utc';
                                         BEGIN
                                             IF pg_temp.seed_skip({seedKey}) THEN
                                                 RETURN;
                                             END IF;

                                             v_tenant := pg_temp.seed_tenant();

                                             IF EXISTS (SELECT 1 FROM "CaseWorkflowForm" WHERE "Guid" = v_form) THEN
                                                 RETURN;
                                             END IF;

                                             v_workflow_id := pg_temp.seed_workflow_id();
                                             v_workflow := pg_temp.seed_workflow_guid();

                                             IF v_workflow IS NULL THEN
                                                 PERFORM pg_temp.seed_not_applied({seedKey}, 'The example workflow could not be resolved.');
                                                 RETURN;
                                             END IF;

                                             INSERT INTO "CaseWorkflowForm" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Html", "EnableHttpEndpoint", "EnableNotification", "Guid")
                                             VALUES (v_workflow_id, {formName}, 1, 0, v_now, 'Administrator', 0, 1, {formHtml}, 0, 0, v_form);

                                             INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                                             SELECT pg_temp.seed_guid('CaseWorkflowFormRole', v_form::text || '/' || r.role::text), v_form, r.role, v_now, 'Administrator', 0, 1
                                             FROM (SELECT DISTINCT u."RoleRegistryGuid" AS role FROM "UserRegistry" u JOIN "UserInTenant" t ON t."User" = u."Name"
                                                   WHERE t."TenantRegistryId" = v_tenant AND u."Name" IN ('Administrator', 'Reviewer', 'Supervisor', 'Analyst') AND u."RoleRegistryGuid" IS NOT NULL) r;

                                             INSERT INTO "ProcessOffer" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey", "SortOrder", "CreatedUser", "CreatedDate")
                                             SELECT pg_temp.seed_guid('ProcessOffer', 'platform-health-review/' || o.kind::text || '/' || o.entity::text), v_tenant, o.kind, o.entity, 'platform-health-review', 10, 'Administrator', v_now
                                             FROM (VALUES (4::smallint, v_workflow),
                                                          (3::smallint, pg_temp.seed_status_guid('Restricted'))) AS o(kind, entity)
                                             WHERE o.entity IS NOT NULL
                                             ON CONFLICT DO NOTHING;
                                         END
                                         $startform$;
                                         """;

        private const string Events = """
                                      DO $events$
                                      DECLARE
                                          v_tenant integer;
                                          v_workflow_id integer;
                                          v_workflow uuid;
                                          v_hook uuid;
                                          v_now timestamp := now() at time zone 'utc';
                                      BEGIN
                                          IF pg_temp.seed_skip({seedKey}) THEN
                                              RETURN;
                                          END IF;

                                          v_tenant := pg_temp.seed_tenant();
                                          v_workflow_id := pg_temp.seed_workflow_id();
                                          v_workflow := pg_temp.seed_workflow_guid();

                                          IF v_workflow IS NULL THEN
                                              PERFORM pg_temp.seed_not_applied({seedKey}, 'The example workflow could not be resolved.');
                                              RETURN;
                                          END IF;

                                          UPDATE "ProcessHook" h SET "Description" = d.description
                                          FROM (VALUES ('Escalate on checklist breach', 'When a checklist item misses its service level, gives a reviewer a task with a due time. Switched off.'),
                                                       ('Triage new cases', 'Routes each new case to a senior or standard review by its priority. Switched off.'),
                                                       ('Information received', 'A note added to a case wakes the process that is waiting for the reply.')) AS d(name, description)
                                          WHERE h."TenantRegistryId" = v_tenant AND h."ScopeId" = v_workflow_id AND h."Name" = d.name AND h."Deleted" = 0
                                            AND h."CreatedUser" = 'Administrator' AND h."UpdatedUser" IS NULL AND h."Description" IS NULL;

                                          INSERT INTO "ProcessHook" ("Guid", "TenantRegistryId", "Name", "Description", "EventKindId", "ScopeId", "ModeId", "DefinitionKey",
                                              "VariableMappingJson", "ReEntrant", "Enabled", "DedupePerBusinessKey", "MaxStartsPerMinute", "MaxConcurrentInstances",
                                              "CreatedDate", "CreatedUser", "Deleted")
                                          SELECT pg_temp.seed_guid('ProcessHook', 'Summarise new cases/' || v_workflow::text), v_tenant, 'Summarise new cases',
                                              'Asks the language model for a short summary of a new case. Switched off, because each case spends a request to the model.',
                                              1, v_workflow_id, 1, 'case-summary-by-language-model',
                                              '{"caseId":"caseId","caseKeyValue":"caseKeyValue","status":"status","priority":"priority"}', false, false, true, 6, 5,
                                              v_now, 'Administrator', 0
                                          WHERE EXISTS (SELECT 1 FROM "ProcessDefinition" p WHERE p."TenantRegistryId" = v_tenant AND p."Deleted" = 0
                                                        AND p."DefinitionKey" = 'case-summary-by-language-model')
                                            AND NOT EXISTS (SELECT 1 FROM "ProcessHook" h WHERE h."Deleted" = 0
                                                        AND (h."Guid" = pg_temp.seed_guid('ProcessHook', 'Summarise new cases/' || v_workflow::text)
                                                        OR (h."TenantRegistryId" = v_tenant AND h."ScopeId" = v_workflow_id AND h."EventKindId" = 1
                                                            AND h."DefinitionKey" = 'case-summary-by-language-model')));

                                          UPDATE "ProcessBinding" b SET "ExpireAfterValue" = 2, "ExpireAfterInterval" = 'd', "ExpireAfterHours" = 48
                                          WHERE b."TenantRegistryId" = v_tenant AND b."Deleted" = 0 AND b."EntityKindId" = 4 AND b."EntityGuid" = v_workflow
                                            AND b."DecisionKindId" = 1 AND b."DefinitionKey" = 'decision-review' AND b."CreatedUser" = 'Administrator'
                                            AND b."UpdatedUser" IS NULL AND b."ExpireAfterHours" IS NULL AND b."ExpireAfterValue" IS NULL;

                                          SELECT h."Guid" INTO v_hook FROM "EntityAnalysisModelReleaseHook" h
                                          WHERE h."EntityAnalysisModelId" = pg_temp.seed_model_id() AND h."Name" = 'Demonstration release (mock bank)'
                                            AND coalesce(h."Deleted", 0) = 0
                                          ORDER BY h."Id" LIMIT 1;

                                          INSERT INTO "ProcessBinding" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey", "ModeId", "VariableMappingJson",
                                              "ReEntrant", "Enabled", "CreatedDate", "CreatedUser", "DecisionKindId", "CompletionPolicyId", "RequiredApprovers", "AllowOutside")
                                          SELECT pg_temp.seed_guid('ProcessBinding', 'decision-review/releasehook/' || v_hook::text), v_tenant, 7, v_hook, 'decision-review', 2,
                                              '{}', false, false, v_now, 'Administrator', 4, 0, 1, true
                                          WHERE v_hook IS NOT NULL
                                            AND EXISTS (SELECT 1 FROM "ProcessDefinition" p WHERE p."TenantRegistryId" = v_tenant AND p."Deleted" = 0 AND p."DefinitionKey" = 'decision-review')
                                            AND NOT EXISTS (SELECT 1 FROM "ProcessBinding" b WHERE b."TenantRegistryId" = v_tenant AND b."Deleted" = 0 AND b."EntityKindId" = 7 AND b."EntityGuid" = v_hook);
                                      END
                                      $events$;
                                      """;

        public async Task SeedAsync(CancellationToken token = default)
        {
            var query = new ExecuteSeedQuery(dbContext);

            await query.ExecuteAsync(CasesSeedName, For(Seed, CasesSeedName), token).ConfigureAwait(false);
            await query.ExecuteAsync(OffersSeedName, For(Offers, OffersSeedName), token).ConfigureAwait(false);
            await query.ExecuteAsync(StartFormSeedName, For(StartForm, StartFormSeedName)
                    .Replace("{formGuid}", Literal(ProcessLibrary.PlatformHealthStartFormGuid))
                    .Replace("{formName}", Literal(ProcessLibrary.PlatformHealthStartFormName))
                    .Replace("{formHtml}", Literal(ProcessLibrary.PlatformHealthStartFormHtml)), token)
                .ConfigureAwait(false);

            await new ProcessScenarioSeeder(dbContext).SeedAsync(token).ConfigureAwait(false);
            await new AskJoobyHealthReviewSeeder(dbContext).SeedAsync(token).ConfigureAwait(false);
            await query.ExecuteAsync(EventsSeedName, For(Events, EventsSeedName), token).ConfigureAwait(false);
        }

        private static string For(string sql, string seedName)
        {
            return sql.Replace("{seedKey}", Literal(SeedAnchors.Key(seedName)));
        }

        private static string Literal(string value)
        {
            return $"'{value.Replace("'", "''")}'";
        }
    }
}