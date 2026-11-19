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

using System.Text;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Service.Process.Library
{
    public sealed class ProcessScenarioSeeder(DbContext dbContext)
    {
        private const string Cases = """
                        DO $seed$
                        DECLARE
                            v_model integer;
                            v_tenant integer;
                            v_model_guid uuid := '90c425fd-101a-420b-91d1-cb7a24a969cc';
                            v_workflow uuid;
                            v_workflow_id integer;
                            v_status uuid;
                            v_fraudulent uuid;
                            v_rule_id integer;
                            v_rule_guid uuid;
                            v_first boolean;
                            v_admin_role uuid;
                            v_grant record;
                            v_now timestamp := date_trunc('minute', now() at time zone 'utc');
                        BEGIN
                            SELECT m."Id", m."TenantRegistryId" INTO v_model, v_tenant FROM "EntityAnalysisModel" m WHERE m."Guid" = v_model_guid AND coalesce(m."Deleted", 0) = 0;

                            IF v_model IS NULL OR v_tenant IS NULL THEN
                                RETURN;
                            END IF;

                            SELECT w."Id", w."Guid" INTO v_workflow_id, v_workflow FROM "CaseWorkflow" w
                            WHERE w."EntityAnalysisModelId" = v_model AND w."Name" = 'Detailed Account Financial Transactions Cases' AND coalesce(w."Deleted", 0) = 0 ORDER BY w."Id" LIMIT 1;

                            SELECT r."Id", r."Guid" INTO v_rule_id, v_rule_guid FROM "EntityAnalysisModelActivationRule" r
                            WHERE r."EntityAnalysisModelId" = v_model AND r."Name" = 'StructuringBroad' AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

                            IF v_workflow IS NULL OR v_rule_id IS NULL THEN
                                RETURN;
                            END IF;

                            IF NOT EXISTS (SELECT 1 FROM "ProcessDefinition" d WHERE d."TenantRegistryId" = v_tenant AND d."Deleted" = 0 AND d."DefinitionKey" = {sentinelProcess}) THEN
                                RETURN;
                            END IF;

                            v_first := NOT EXISTS (SELECT 1 FROM "Case" c WHERE c."CaseKeyValue" = {sentinel} AND c."CaseWorkflowGuid" = v_workflow);

                            CREATE TEMP TABLE scn ON COMMIT DROP AS
                            SELECT k.kv, k.status_name, k.held, gen_random_uuid() AS guid, v_now - interval '3 hours' AS created, 5000 + k.n * 150 AS amount, k.n, s."Guid" AS status_guid
                            FROM (VALUES {cases}) AS k(kv, status_name, held, n)
                            JOIN "CaseWorkflowStatus" s ON s."CaseWorkflowId" = v_workflow_id AND s."Name" = k.status_name AND coalesce(s."Deleted", 0) = 0
                            WHERE NOT EXISTS (SELECT 1 FROM "Case" c WHERE c."CaseKeyValue" = k.kv AND c."CaseWorkflowGuid" = v_workflow);

                            ALTER TABLE scn ADD COLUMN ajson jsonb;

                            UPDATE scn p SET ajson = jsonb_build_object(
                                'payload', jsonb_build_object('TxnId', 'PRCS-TXN-' || p.kv, 'TxnDateTime', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS'), 'AccountId', p.kv, 'CurrencyAmount', p.amount, 'AmountEUR', p.amount, 'Currency', 'EUR',
                                    'BillingCountry', 'GB', 'ChannelId', CASE WHEN p.held THEN 'HoldDemo' ELSE 'Transfer' END, 'ResponseCode', '0', 'AccountLatitude', 51.5074, 'AccountLongitude', -0.1278),
                                'tag', '[]'::jsonb, 'activation', jsonb_build_object('StructuringBroad', jsonb_build_object('visible', true, 'forced', false)), 'shadowActivation', '{}'::jsonb, 'abstraction', '{}'::jsonb, 'ttlCounter', '{}'::jsonb,
                                'responseElevation', jsonb_build_object('value', 2, 'name', 'Level 2', 'createdDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"')),
                                'prevailingEntityAnalysisModelActivationRuleName', 'StructuringBroad', 'entityAnalysisModelActivationRuleCount', 1, 'entityAnalysisModelGuid', v_model_guid::text,
                                'entityAnalysisModelName', 'Detailed Account Financial Transactions', 'entityAnalysisModelInstanceEntryGuid', p.guid::text,
                                'createdDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"'), 'referenceDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"'), 'createCase', true)
                                || CASE WHEN p.held THEN jsonb_build_object('hold', jsonb_build_object('stateId', 1, 'rangeId', 1, 'rangeName', 'Hold for review', 'rangeMinimum', 2, 'rangeMaximum', 3, 'elevation', 2,
                                    'stampedDate', to_char(p.created, 'YYYY-MM-DD"T"HH24:MI:SS"Z"'), 'legs', '[]'::jsonb)) ELSE '{}'::jsonb END;

                            INSERT INTO "Archive" ("Json", "EntityAnalysisModelInstanceEntryGuid", "EntryKeyValue", "ResponseElevation", "EntityAnalysisModelActivationRuleId", "EntityAnalysisModelId", "ActivationRuleCount", "CreatedDate", "ReferenceDate", "Version")
                            SELECT p.ajson, p.guid, 'PRCS-TXN-' || p.kv, 2, v_rule_id, v_model, 1, p.created, p.created, 1 FROM scn p;

                            INSERT INTO "ArchiveKey" ("ProcessingTypeId", "Key", "KeyValueString", "KeyValueFloat", "EntityAnalysisModelInstanceEntryGuid", "Version")
                            SELECT 1, k.key, k.sv, k.fv, p.guid, 1 FROM scn p CROSS JOIN LATERAL (VALUES ('AccountId', p.kv, NULL::double precision), ('AmountEUR', NULL, p.amount::double precision), ('BillingCountry', 'GB', NULL)) AS k(key, sv, fv);

                            INSERT INTO "Case" ("EntityAnalysisModelInstanceEntryGuid", "CaseWorkflowGuid", "CaseWorkflowStatusGuid", "CreatedDate", "Locked", "ClosedStatusId", "ClosedDate", "ClosedUser", "CaseKey", "CaseKeyValue", "Diary", "DiaryTypeId", "DiaryDate", "Rating",
                                "Json", "LastClosedStatus", "EntityAnalysisModelActivationRuleGuid", "QaSampleStatusId", "RiskLaneId", "RiskPriority", "RiskLikelihoodProbability", "RiskNextDeadlineDate", "RiskValue", "RiskSequence", "RiskCheckedDate",
                                "LegalHold")
                            SELECT p.guid, v_workflow, p.status_guid, p.created, 0, 0, NULL, NULL, 'AccountId', p.kv, CASE WHEN p.held THEN 1 ELSE 0 END, CASE WHEN p.held THEN 4 ELSE 1 END, CASE WHEN p.held THEN v_now + interval '6 hours' END, 0,
                                   p.ajson, 0, v_rule_guid, 0, 4, 50, 0.3, p.created + interval '480 minutes', p.amount::double precision, 1, v_now + interval '10 years',
                                   0
                            FROM scn p;

                            INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "After", "CreatedUser", "CreatedDate", "CaseKey", "CaseKeyValue", "CaseId")
                            SELECT 4, NULL, NULL, 'Administrator', p.created + interval '20 minutes', 'AccountId', p.kv, c."Id"
                            FROM scn p JOIN "Case" c ON c."EntityAnalysisModelInstanceEntryGuid" = p.guid AND c."CaseWorkflowGuid" = v_workflow;

                            INSERT INTO "CaseStatusTransition" ("CaseId", "CaseWorkflowGuid", "CaseWorkflowStatusGuid", "PreviousCaseWorkflowStatusGuid", "EnterReasonId", "EnteredDate", "EnteredUser", "ExitReasonId", "ExitedDate", "ExitedUser", "DurationSeconds")
                            SELECT c."Id", v_workflow, p.status_guid, NULL, 1, p.created, 'Automation', NULL, NULL, NULL, NULL
                            FROM scn p JOIN "Case" c ON c."EntityAnalysisModelInstanceEntryGuid" = p.guid AND c."CaseWorkflowGuid" = v_workflow;

                            IF v_first THEN
                                SELECT u."RoleRegistryGuid" INTO v_admin_role FROM "UserRegistry" u WHERE u."Name" = 'Administrator' AND coalesce(u."Deleted", 0) = 0 LIMIT 1;

                                IF v_admin_role IS NOT NULL THEN
                                    INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                                    SELECT gen_random_uuid(), v_workflow, n."Guid", now() at time zone 'utc', 'Administrator', 0, 1
                                    FROM "RoleRegistry" n
                                    WHERE n."TenantRegistryId" = v_tenant AND n."Name" IN ('Process Supervisor', 'Process Analyst') AND coalesce(n."Deleted", 0) = 0
                                      AND EXISTS (SELECT 1 FROM "CaseWorkflowRole" a WHERE a."CaseWorkflowGuid" = v_workflow AND a."RoleRegistryGuid" = v_admin_role AND coalesce(a."Deleted", 0) = 0)
                                      AND NOT EXISTS (SELECT 1 FROM "CaseWorkflowRole" x WHERE x."CaseWorkflowGuid" = v_workflow AND x."RoleRegistryGuid" = n."Guid");

                                    FOR v_grant IN SELECT * FROM (VALUES ('CaseWorkflowStatusRole', 'CaseWorkflowStatusGuid', 'CaseWorkflowStatus'), ('CaseWorkflowActionRole', 'CaseWorkflowActionGuid', 'CaseWorkflowAction'),
                                        ('CaseWorkflowDisplayRole', 'CaseWorkflowDisplayGuid', 'CaseWorkflowDisplay'), ('CaseWorkflowFilterRole', 'CaseWorkflowFilterGuid', 'CaseWorkflowFilter'),
                                        ('CaseWorkflowFormRole', 'CaseWorkflowFormGuid', 'CaseWorkflowForm'), ('CaseWorkflowMacroRole', 'CaseWorkflowMacroGuid', 'CaseWorkflowMacro'),
                                        ('CaseWorkflowXPathRole', 'CaseWorkflowXPathGuid', 'CaseWorkflowXPath')) AS g(role_table, entity_column, entity_table)
                                    LOOP
                                        EXECUTE format('INSERT INTO "%1$s" ("Guid", "%2$s", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version") '
                                            || 'SELECT gen_random_uuid(), a."%2$s", n."Guid", now() at time zone ''utc'', ''Administrator'', 0, 1 '
                                            || 'FROM "%1$s" a JOIN "%3$s" e ON e."Guid" = a."%2$s" AND e."CaseWorkflowId" = $1 '
                                            || 'CROSS JOIN "RoleRegistry" n '
                                            || 'WHERE a."RoleRegistryGuid" = $2 AND coalesce(a."Deleted", 0) = 0 AND n."TenantRegistryId" = $3 '
                                            || 'AND n."Name" IN (''Process Supervisor'', ''Process Analyst'') AND coalesce(n."Deleted", 0) = 0 '
                                            || 'AND NOT EXISTS (SELECT 1 FROM "%1$s" x WHERE x."%2$s" = a."%2$s" AND x."RoleRegistryGuid" = n."Guid")',
                                            v_grant.role_table, v_grant.entity_column, v_grant.entity_table) USING v_workflow_id, v_admin_role, v_tenant;
                                    END LOOP;
                                END IF;

                                INSERT INTO "CaseWorkflowReleaseHook" ("Guid", "CaseWorkflowGuid", "Name", "Active", "Locked", "SourceField", "SourceValue", "ReleaseUrl", "RefuseUrl", "HttpEndpointTypeId", "CreatedDate", "CreatedUser", "Deleted", "Version")
                                SELECT gen_random_uuid(), v_workflow, 'Demonstration hold (nothing is called)', 1, 0, 'ChannelId', 'HoldDemo', NULL, NULL, 1, now() at time zone 'utc', 'Administrator', 0, 1
                                WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowReleaseHook" h WHERE h."CaseWorkflowGuid" = v_workflow AND h."Name" = 'Demonstration hold (nothing is called)');

                                INSERT INTO "ProcessOffer" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey", "SortOrder", "CreatedUser", "CreatedDate")
                                SELECT gen_random_uuid(), v_tenant, 4, v_workflow, o.key, 20 + o.sort, 'Administrator', now() at time zone 'utc'
                                FROM (VALUES {offers}) AS o(key, sort)
                                WHERE EXISTS (SELECT 1 FROM "ProcessDefinition" d WHERE d."TenantRegistryId" = v_tenant AND d."Deleted" = 0 AND d."DefinitionKey" = o.key)
                                ON CONFLICT DO NOTHING;

                                UPDATE "ProcessBinding" b SET "DefinitionKey" = {hold}, "Enabled" = true, "RequiredApprovers" = 2
                                WHERE b."TenantRegistryId" = v_tenant AND b."Deleted" = 0 AND b."EntityKindId" = 4 AND b."EntityGuid" = v_workflow AND b."DecisionKindId" IN (4, 5)
                                  AND b."DefinitionKey" = 'decision-review' AND b."Enabled" = false AND b."UpdatedUser" IS NULL
                                  AND EXISTS (SELECT 1 FROM "ProcessDefinition" d WHERE d."TenantRegistryId" = v_tenant AND d."Deleted" = 0 AND d."DefinitionKey" = {hold});

                                UPDATE "ProcessBinding" b SET "Enabled" = true
                                WHERE b."TenantRegistryId" = v_tenant AND b."Deleted" = 0 AND b."EntityKindId" = 4 AND b."EntityGuid" = v_workflow AND b."DecisionKindId" = 3
                                  AND b."DefinitionKey" = 'decision-review' AND b."Enabled" = false AND b."UpdatedUser" IS NULL;

                                SELECT s."Guid" INTO v_fraudulent FROM "CaseWorkflowStatus" s WHERE s."CaseWorkflowId" = v_workflow_id AND s."Name" = 'Fraudulent' AND coalesce(s."Deleted", 0) = 0 LIMIT 1;

                                IF v_fraudulent IS NOT NULL AND EXISTS (SELECT 1 FROM "ProcessDefinition" d WHERE d."TenantRegistryId" = v_tenant AND d."Deleted" = 0 AND d."DefinitionKey" = 'decision-two-reviews') THEN
                                    INSERT INTO "ProcessBinding" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey", "ModeId", "VariableMappingJson", "ReEntrant", "Enabled", "CreatedDate", "CreatedUser", "DecisionKindId", "CompletionPolicyId", "RequiredApprovers", "AllowOutside")
                                    VALUES (gen_random_uuid(), v_tenant, 3, v_fraudulent, 'decision-two-reviews', 2, '{}', false, true, now() at time zone 'utc', 'Administrator', 2, 0, 2, true)
                                    ON CONFLICT DO NOTHING;
                                END IF;
                            END IF;
                        END
                        $seed$;
                        """;

        private const string Form = """
                        DO $form$
                        DECLARE
                            v_model integer;
                            v_tenant integer;
                            v_workflow_id integer;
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

                            SELECT w."Id" INTO v_workflow_id FROM "CaseWorkflow" w
                            WHERE w."EntityAnalysisModelId" = v_model AND w."Name" = 'Detailed Account Financial Transactions Cases' AND coalesce(w."Deleted", 0) = 0 ORDER BY w."Id" LIMIT 1;

                            IF v_workflow_id IS NULL THEN
                                RETURN;
                            END IF;

                            INSERT INTO "CaseWorkflowForm" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Html", "EnableHttpEndpoint", "EnableNotification", "Guid")
                            VALUES (v_workflow_id, {formName}, 1, 0, v_now, 'Administrator', 0, 1, {formHtml}, 0, 0, v_form);

                            INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
                            SELECT gen_random_uuid(), v_form, r.role, v_now, 'Administrator', 0, 1
                            FROM (SELECT DISTINCT u."RoleRegistryGuid" AS role FROM "UserRegistry" u JOIN "UserInTenant" t ON t."User" = u."Name"
                                  WHERE t."TenantRegistryId" = v_tenant AND u."Name" IN ('Administrator', 'Reviewer', 'Supervisor', 'Analyst') AND u."RoleRegistryGuid" IS NOT NULL) r;
                        END
                        $form$;
                        """;

        public async Task SeedAsync(CancellationToken token = default)
        {
            var cases = string.Join(", ", ProcessScenarioCatalogue.Cases.Select((c, i) =>
                $"({Literal(c.Key)}, {Literal(c.Status)}, {(c.Held ? "true" : "false")}, {i + 10})"));

            var offered = ProcessScenarioCatalogue.LibraryKeys
                .Where(k => k is not ProcessScenarioLibrary.ModelChangeControlKey and not ProcessScenarioLibrary.PaymentHoldKey)
                .Select((k, i) => $"({Literal(k)}, {i})");

            var sql = new StringBuilder(Cases)
                .Replace("{sentinel}", Literal(ProcessScenarioCatalogue.Sentinel))
                .Replace("{sentinelProcess}", Literal(ProcessScenarioLibrary.SanctionsHitKey))
                .Replace("{cases}", cases)
                .Replace("{offers}", string.Join(", ", offered))
                .Replace("{hold}", Literal(ProcessScenarioLibrary.PaymentHoldKey))
                .ToString();

            await dbContext.ExecuteAsync(sql, token).ConfigureAwait(false);

            await dbContext.ExecuteAsync(Form
                    .Replace("{formGuid}", Literal(ProcessScenarioLibrary.IntakeFormGuid))
                    .Replace("{formName}", Literal(ProcessScenarioLibrary.IntakeFormName))
                    .Replace("{formHtml}", Literal(ProcessScenarioLibrary.IntakeFormHtml)), token)
                .ConfigureAwait(false);
        }

        private static string Literal(string value)
        {
            return $"'{value.Replace("'", "''")}'";
        }
    }
}
