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
    public sealed class ProcessDemonstrationSeeder(DbContext dbContext)
    {
        private const string Seed = """
                        DO $seed$
                        DECLARE
                            v_model integer;
                            v_model_guid uuid := '90c425fd-101a-420b-91d1-cb7a24a969cc';
                            v_workflow uuid;
                            v_workflow_id integer;
                            v_open uuid;
                            v_closed uuid;
                            v_rule_id integer;
                            v_rule_guid uuid;
                            v_now timestamp := date_trunc('minute', now() at time zone 'utc');
                        BEGIN
                            SELECT m."Id" INTO v_model FROM "EntityAnalysisModel" m WHERE m."Guid" = v_model_guid AND coalesce(m."Deleted", 0) = 0;

                            IF v_model IS NULL THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "Case" WHERE "CaseKeyValue" LIKE 'PRC-%' LIMIT 1) THEN
                                RETURN;
                            END IF;

                            SELECT w."Id", w."Guid" INTO v_workflow_id, v_workflow FROM "CaseWorkflow" w
                            WHERE w."EntityAnalysisModelId" = v_model AND w."Name" = 'Detailed Account Financial Transactions Cases' AND coalesce(w."Deleted", 0) = 0 ORDER BY w."Id" LIMIT 1;

                            SELECT s."Guid" INTO v_open FROM "CaseWorkflowStatus" s WHERE s."CaseWorkflowId" = v_workflow_id AND s."Name" = 'Restricted' AND coalesce(s."Deleted", 0) = 0 LIMIT 1;
                            SELECT s."Guid" INTO v_closed FROM "CaseWorkflowStatus" s WHERE s."CaseWorkflowId" = v_workflow_id AND s."Name" = 'Reported' AND coalesce(s."Deleted", 0) = 0 LIMIT 1;
                            SELECT r."Id", r."Guid" INTO v_rule_id, v_rule_guid FROM "EntityAnalysisModelActivationRule" r
                            WHERE r."EntityAnalysisModelId" = v_model AND r."Name" = 'StructuringBroad' AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

                            IF v_workflow IS NULL OR v_open IS NULL OR v_closed IS NULL OR v_rule_id IS NULL THEN
                                RETURN;
                            END IF;

                            CREATE TEMP TABLE prc ON COMMIT DROP AS
                            SELECT k.kv, k.is_closed, gen_random_uuid() AS guid, v_now - interval '3 hours' AS created, v_now - interval '10 minutes' AS closed_at, 4800 + k.n * 250 AS amount, k.n
                            FROM (VALUES ('PRC-CLOSE-1', false, 1), ('PRC-CLOSE-2', false, 2), ('PRC-CLOSE-3', false, 3), ('PRC-CLOSE-4', false, 4),
                                         ('PRC-REOPEN-1', true, 5), ('PRC-REOPEN-2', true, 6)) AS k(kv, is_closed, n);

                            ALTER TABLE prc ADD COLUMN ajson jsonb;

                            UPDATE prc p SET ajson = jsonb_build_object(
                                'payload', jsonb_build_object('TxnId', 'PRC-TXN-' || p.n, 'TxnDateTime', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS'), 'AccountId', p.kv, 'CurrencyAmount', p.amount, 'AmountEUR', p.amount, 'Currency', 'EUR',
                                    'BillingCountry', 'GB', 'ChannelId', 'Transfer', 'ResponseCode', '0', 'AccountLatitude', 51.5074, 'AccountLongitude', -0.1278),
                                'tag', '[]'::jsonb, 'activation', jsonb_build_object('StructuringBroad', jsonb_build_object('visible', true, 'forced', false)), 'shadowActivation', '{}'::jsonb, 'abstraction', '{}'::jsonb, 'ttlCounter', '{}'::jsonb,
                                'responseElevation', jsonb_build_object('value', 2, 'name', 'Level 2', 'createdDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"')),
                                'prevailingEntityAnalysisModelActivationRuleName', 'StructuringBroad', 'entityAnalysisModelActivationRuleCount', 1, 'entityAnalysisModelGuid', v_model_guid::text,
                                'entityAnalysisModelName', 'Detailed Account Financial Transactions', 'entityAnalysisModelInstanceEntryGuid', p.guid::text,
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
                            v_model integer;
                            v_tenant integer;
                            v_workflow_id integer;
                            v_workflow uuid;
                            v_restricted uuid;
                            v_first uuid;
                        BEGIN
                            SELECT m."Id", m."TenantRegistryId" INTO v_model, v_tenant FROM "EntityAnalysisModel" m WHERE m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc' AND coalesce(m."Deleted", 0) = 0;

                            IF v_model IS NULL OR v_tenant IS NULL THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "ProcessOffer" WHERE "TenantRegistryId" = v_tenant AND "Deleted" = 0) THEN
                                RETURN;
                            END IF;

                            SELECT w."Id", w."Guid" INTO v_workflow_id, v_workflow FROM "CaseWorkflow" w
                            WHERE w."EntityAnalysisModelId" = v_model AND w."Name" = 'Detailed Account Financial Transactions Cases' AND coalesce(w."Deleted", 0) = 0 ORDER BY w."Id" LIMIT 1;

                            IF v_workflow IS NULL THEN
                                RETURN;
                            END IF;

                            SELECT s."Guid" INTO v_restricted FROM "CaseWorkflowStatus" s WHERE s."CaseWorkflowId" = v_workflow_id AND s."Name" = 'Restricted' AND coalesce(s."Deleted", 0) = 0 LIMIT 1;
                            SELECT s."Guid" INTO v_first FROM "CaseWorkflowStatus" s WHERE s."CaseWorkflowId" = v_workflow_id AND s."Name" = 'First Line Review' AND coalesce(s."Deleted", 0) = 0 LIMIT 1;

                            INSERT INTO "ProcessOffer" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey", "SortOrder", "CreatedUser", "CreatedDate")
                            SELECT gen_random_uuid(), v_tenant, o.kind, o.entity, o.key, o.sort, 'Administrator', now() at time zone 'utc'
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
                            v_model integer;
                            v_tenant integer;
                            v_workflow_id integer;
                            v_workflow uuid;
                            v_form uuid := {formGuid}::uuid;
                            v_now timestamp := now() at time zone 'utc';
                        BEGIN
                            SELECT m."Id", m."TenantRegistryId" INTO v_model, v_tenant FROM "EntityAnalysisModel" m WHERE m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc' AND coalesce(m."Deleted", 0) = 0;

                            IF v_model IS NULL OR v_tenant IS NULL THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "CaseWorkflowForm" WHERE "Guid" = v_form) THEN
                                RETURN;
                            END IF;

                            SELECT w."Id", w."Guid" INTO v_workflow_id, v_workflow FROM "CaseWorkflow" w
                            WHERE w."EntityAnalysisModelId" = v_model AND w."Name" = 'Detailed Account Financial Transactions Cases' AND coalesce(w."Deleted", 0) = 0 ORDER BY w."Id" LIMIT 1;

                            IF v_workflow IS NULL THEN
                                RETURN;
                            END IF;

                            INSERT INTO "CaseWorkflowForm" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Html", "EnableHttpEndpoint", "EnableNotification", "Guid")
                            VALUES (v_workflow_id, {formName}, 1, 0, v_now, 'Administrator', 0, 1, {formHtml}, 0, 0, v_form);

                            INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT gen_random_uuid(), v_form, r.role, v_now, 'Administrator', 0, 1
                            FROM (SELECT DISTINCT u."RoleRegistryGuid" AS role FROM "UserRegistry" u JOIN "UserInTenant" t ON t."User" = u."Name"
                                  WHERE t."TenantRegistryId" = v_tenant AND u."Name" IN ('Administrator', 'Reviewer', 'Supervisor', 'Analyst') AND u."RoleRegistryGuid" IS NOT NULL) r;

                            INSERT INTO "ProcessOffer" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey", "SortOrder", "CreatedUser", "CreatedDate")
                            SELECT gen_random_uuid(), v_tenant, o.kind, o.entity, 'platform-health-review', 10, 'Administrator', v_now
                            FROM (VALUES (4::smallint, v_workflow),
                                         (3::smallint, (SELECT s."Guid" FROM "CaseWorkflowStatus" s WHERE s."CaseWorkflowId" = v_workflow_id AND s."Name" = 'Restricted' AND coalesce(s."Deleted", 0) = 0 LIMIT 1))) AS o(kind, entity)
                            WHERE o.entity IS NOT NULL
                            ON CONFLICT DO NOTHING;
                        END
                        $startform$;
                        """;

        public async Task SeedAsync(CancellationToken token = default)
        {
            await dbContext.ExecuteAsync(Seed, token).ConfigureAwait(false);
            await dbContext.ExecuteAsync(Offers, token).ConfigureAwait(false);
            await dbContext.ExecuteAsync(StartForm
                .Replace("{formGuid}", Literal(ProcessLibrary.PlatformHealthStartFormGuid))
                .Replace("{formName}", Literal(ProcessLibrary.PlatformHealthStartFormName))
                .Replace("{formHtml}", Literal(ProcessLibrary.PlatformHealthStartFormHtml)), token)
                .ConfigureAwait(false);

            await new ProcessScenarioSeeder(dbContext).SeedAsync(token).ConfigureAwait(false);
            await new AskJoobyHealthReviewSeeder(dbContext).SeedAsync(token).ConfigureAwait(false);
        }

        private static string Literal(string value)
        {
            return $"'{value.Replace("'", "''")}'";
        }
    }
}
