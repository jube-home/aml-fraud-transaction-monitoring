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

namespace Jube.Migrations.Branches.CaseNarrative
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(2026112010400000)]
    public class SeedCaseNarrativeDemonstration : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql("""
                        DO $seed$
                        DECLARE
                            v_model integer;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedCaseNarrativeDemonstration') THEN
                                RETURN;
                            END IF;

                            v_model := pg_temp.seed_model_id();

                            UPDATE "CaseWorkflow" w SET "EnableNarrative" = 1
                            WHERE w."Id" = pg_temp.seed_workflow_id() AND w."EnableNarrative" IS NULL AND pg_temp.seed_is_as_seeded('CaseWorkflow', w."Guid");

                            CREATE TEMP TABLE nar ON COMMIT DROP AS
                            SELECT c."Id" AS case_id, c."CaseKey", c."CaseKeyValue", c."ClosedStatusId", c."ClosedReasonId", c."ClosedDate", c."CreatedDate",
                                   r."Name" AS rule_name,
                                   (c."Json"->'payload'->>'AmountEUR')::numeric AS amount,
                                   c."Json"->'payload'->>'ChannelId' AS channel,
                                   c."Json"->'payload'->>'BillingCountry' AS country,
                                   coalesce(nullif(c."Json"->'payload'->>'TxnDateTime', '')::timestamp, c."CreatedDate") AS txn_at,
                                   (SELECT count(*) FROM jsonb_object_keys(coalesce(a."Json"->'activation', '{}'::jsonb))) AS checks,
                                   abs(hashtext('nar' || c."Id")) AS h
                            FROM "Case" c
                            JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = v_model AND w."Name" NOT LIKE 'Smoke:%' AND coalesce(w."Deleted", 0) = 0
                            LEFT JOIN "EntityAnalysisModelActivationRule" r ON r."Guid" = c."EntityAnalysisModelActivationRuleGuid"
                            LEFT JOIN "Archive" a ON a."EntityAnalysisModelInstanceEntryGuid" = c."EntityAnalysisModelInstanceEntryGuid"
                            WHERE c."CaseKey" IS NOT NULL AND c."CaseKeyValue" IS NOT NULL
                              AND (c."ClosedStatusId" IN (0, 1) OR (c."ClosedStatusId" IN (2, 3, 4) AND c."ClosedReasonId" = 5));

                            DELETE FROM nar WHERE case_id NOT IN (
                                SELECT case_id FROM nar WHERE "ClosedStatusId" IN (0, 1)
                                UNION ALL
                                SELECT case_id FROM (SELECT case_id FROM nar WHERE "ClosedStatusId" IN (2, 3, 4) ORDER BY "ClosedDate" DESC NULLS LAST LIMIT 120) closed
                            );

                            DELETE FROM nar WHERE EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = nar.case_id AND n."KindId" = 2);

                            CREATE TEMP TABLE nar_text ON COMMIT DROP AS
                            SELECT n.*,
                                   'On ' || to_char(n.txn_at, 'FMDD FMMonth YYYY') || ' a payment of about ' || CASE WHEN n.amount IS NULL THEN 'an unrecorded amount' ELSE to_char(round(n.amount), 'FM999,999,990') || ' euros' END
                                       || ' was made from the account ' || n."CaseKeyValue"
                                       || CASE n.channel WHEN 'ATM' THEN ' at a cash machine' WHEN 'Web' THEN ' through online banking' WHEN 'Card' THEN ' by card' WHEN 'P2P' THEN ' to another person' WHEN 'Transfer' THEN ' as a bank transfer' ELSE '' END
                                       || CASE WHEN n.country IS NULL OR n.country = '' THEN '' ELSE ', billed to ' || n.country END || '.' AS p1,
                                   CASE
                                       WHEN n.rule_name ILIKE 'Structuring%' THEN 'The payment was one of a run of payments kept just below the amount that would normally prompt a check, repeated over a short period, which is a recognised way of avoiding attention.'
                                       WHEN n.rule_name ILIKE 'RapidVelocity%' THEN 'The payment came in an unusually fast run of payments, far quicker than the account''s normal pace.'
                                       WHEN n.rule_name = 'ImpossibleTravel' THEN 'The account was used in places too far apart for one person to have travelled between in the time that passed.'
                                       WHEN n.rule_name = 'MuleRingFanOut' THEN 'Money arrived in the account and was passed on quickly to several different recipients, a pattern often seen when an account is used to move funds for others.'
                                       WHEN n.rule_name = 'HighRiskCountryCrossing' THEN 'The payment involved a country that the institution treats as higher risk.'
                                       WHEN n.rule_name ILIKE 'Graph%' THEN 'The account is connected, through shared payees or devices, to accounts the institution has already confirmed as fraudulent.'
                                       WHEN n.rule_name ILIKE 'Svirfd%' THEN 'The payment was made from an internet address that does not match where the customer normally is, or that belongs to a hosting or anonymising service.'
                                       WHEN n.rule_name ILIKE 'ThresholdSanctions%' THEN 'The name of the recipient is close to a name on a sanctions list and could not be ruled out automatically.'
                                       WHEN n.rule_name ILIKE '%Threshold%' OR n.rule_name ILIKE '%Volume%' THEN 'The volume of activity on the account was well above its usual level.'
                                       ELSE 'The activity differed from what is normal for this account.'
                                   END
                                       || CASE WHEN n.checks > 1 THEN ' ' || n.checks || ' separate checks in the institution''s monitoring flagged it.' ELSE '' END AS p2,
                                   CASE
                                       WHEN n."ClosedStatusId" IN (2, 3, 4) THEN 'The institution opened a case, an analyst reviewed the account and the payments, and the activity was assessed as suspicious. It was reported to the authorities on ' || to_char(coalesce(n."ClosedDate", n."CreatedDate"), 'FMDD FMMonth YYYY') || ' and the case was closed.'
                                       ELSE 'The institution opened a case on ' || to_char(n."CreatedDate", 'FMDD FMMonth YYYY') || '. The case is open and an analyst is reviewing it; no decision has been reached.'
                                   END AS p3,
                                   (n."ClosedStatusId" IN (0, 1) AND n.h % 8 = 0) AS two_versions,
                                   least(n."CreatedDate" + interval '1 hour' + (n.h % 50) * interval '1 minute', now() at time zone 'utc') AS written_at
                            FROM nar n;

                            INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId", "IsFinding", "Version")
                            SELECT CASE WHEN t.two_versions THEN t.p1 || chr(10) || chr(10) || t.p2 ELSE t.p1 || chr(10) || chr(10) || t.p2 || chr(10) || chr(10) || t.p3 END,
                                   t.written_at, t."CaseKey", 'Administrator', t."CaseKeyValue", t.case_id, 2, 2, false, 1
                            FROM nar_text t;

                            INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId", "IsFinding", "Version", "SupersedesNoteId")
                            SELECT t.p1 || chr(10) || chr(10) || t.p2 || chr(10) || chr(10) || t.p3,
                                   least(t.written_at + interval '6 hours', now() at time zone 'utc'), t."CaseKey", 'Administrator', t."CaseKeyValue", t.case_id, 2, 2, false, 2, first."Id"
                            FROM nar_text t
                            JOIN "CaseNote" first ON first."CaseId" = t.case_id AND first."KindId" = 2 AND first."Version" = 1
                            WHERE t.two_versions;
                        END
                        $seed$;
                        """);
            Execute.Sql(SeedAnchors.Done(nameof(SeedCaseNarrativeDemonstration)));
        }

        public override void Down()
        {
        }
    }
}
