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

    [Migration(2026112212000000)]
    public class SeedDemonstrationFromExecution : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            SeedAskJoobySettingHistory();
            SeedAskJoobyPromptAdditions();
            SeedModelGovernance();
            SeedEntityRiskRatings();
            SeedWorkingCalendarHolidays();
            SeedSavedJournalViews();
            SeedRuleBacktests();
            Execute.Sql(SeedAnchors.Done(nameof(SeedDemonstrationFromExecution)));
        }

        public override void Down()
        {
        }

        private void SeedAskJoobySettingHistory()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationFromExecution') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobySetting" e WHERE e."TenantRegistryId" = v_tenant) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobySetting" ("TenantRegistryId", "Key", "Value", "Version", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT v_tenant, 'AskJoobyRootWallClockSeconds', '300', 3, v_now + (timestamp '2026-11-22T15:12:30.90044' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:12:56.78022' - timestamp '2026-11-22T15:40:28'), 'Administrator', 1, v_now + (timestamp '2026-11-22T15:12:56.821011' - timestamp '2026-11-22T15:40:28'), 'Administrator'
                            WHERE NOT EXISTS (SELECT 1 FROM "AskJoobySetting" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyRootWallClockSeconds');

                            INSERT INTO "AskJoobySetting" ("TenantRegistryId", "Key", "Value", "Version", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT v_tenant, 'AskJoobyMaxSearchesPerTurn', '10', 1, v_now + (timestamp '2026-11-22T15:12:56.863854' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:12:56.863854' - timestamp '2026-11-22T15:40:28'), 'Administrator', 1, v_now + (timestamp '2026-11-22T15:12:56.884932' - timestamp '2026-11-22T15:40:28'), 'Administrator'
                            WHERE NOT EXISTS (SELECT 1 FROM "AskJoobySetting" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyMaxSearchesPerTurn');

                            INSERT INTO "AskJoobySettingVersion" ("AskJoobySettingId", "TenantRegistryId", "Key", "Value", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1), v_tenant, 'AskJoobyRootWallClockSeconds', '300', 1, 1, NULL, 'Shortened while the demonstration was tuned: a wandering turn should give up after five minutes.', v_now + (timestamp '2026-11-22T15:12:30.915132' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobySettingVersion" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyRootWallClockSeconds' AND e."Version" = 1);

                            INSERT INTO "AskJoobySettingVersion" ("AskJoobySettingId", "TenantRegistryId", "Key", "Value", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1), v_tenant, 'AskJoobyRootWallClockSeconds', '420', 2, 1, NULL, 'Five minutes cut off two analytics turns that were still gathering evidence; seven is the compromise.', v_now + (timestamp '2026-11-22T15:12:31.126977' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobySettingVersion" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyRootWallClockSeconds' AND e."Version" = 2);

                            INSERT INTO "AskJoobySettingVersion" ("AskJoobySettingId", "TenantRegistryId", "Key", "Value", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1), v_tenant, 'AskJoobyRootWallClockSeconds', '300', 3, 3, 1, 'Back to five minutes for the supervised pilot week.', v_now + (timestamp '2026-11-22T15:12:56.780793' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobySettingVersion" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyRootWallClockSeconds' AND e."Version" = 3);

                            INSERT INTO "AskJoobySettingVersion" ("AskJoobySettingId", "TenantRegistryId", "Key", "Value", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1), v_tenant, 'AskJoobyRootWallClockSeconds', NULL, 4, 2, NULL, 'Pilot finished: the platform default applies again.', v_now + (timestamp '2026-11-22T15:12:56.830674' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyRootWallClockSeconds' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobySettingVersion" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyRootWallClockSeconds' AND e."Version" = 4);

                            INSERT INTO "AskJoobySettingVersion" ("AskJoobySettingId", "TenantRegistryId", "Key", "Value", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyMaxSearchesPerTurn' ORDER BY p."Id" LIMIT 1), v_tenant, 'AskJoobyMaxSearchesPerTurn', '10', 1, 1, NULL, 'Seven documentation searches in one turn was the heaviest seen in review; ten leaves headroom.', v_now + (timestamp '2026-11-22T15:12:56.864684' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyMaxSearchesPerTurn' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobySettingVersion" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyMaxSearchesPerTurn' AND e."Version" = 1);

                            INSERT INTO "AskJoobySettingVersion" ("AskJoobySettingId", "TenantRegistryId", "Key", "Value", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyMaxSearchesPerTurn' ORDER BY p."Id" LIMIT 1), v_tenant, 'AskJoobyMaxSearchesPerTurn', NULL, 2, 2, NULL, 'Reviewed with the analysts: the default of sixteen stays.', v_now + (timestamp '2026-11-22T15:12:56.885449' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobySetting" p WHERE p."TenantRegistryId" = v_tenant AND p."Key" = 'AskJoobyMaxSearchesPerTurn' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobySettingVersion" e WHERE e."TenantRegistryId" = v_tenant AND e."Key" = 'AskJoobyMaxSearchesPerTurn' AND e."Version" = 2);
                        END
                        $seed$;
                        """""");
        }

        private void SeedAskJoobyPromptAdditions()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationFromExecution') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "AskJoobyPromptAddition" e WHERE e."TenantRegistryId" = v_tenant) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "AskJoobyPromptAddition" ("Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT '9f0e7c07-8bb7-4536-8664-e94d39de5fa7', v_tenant, 'Narrative', 'Write every amount with its three letter currency code after the figure, for example 630 EUR, and never a currency symbol.', 'Regulator feedback: currency symbols were ambiguous in exported narratives.', false, 4, v_now + (timestamp '2026-11-22T15:13:06.892759' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:21.34415' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAddition" e WHERE e."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7');

                            INSERT INTO "AskJoobyPromptAddition" ("Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT '3762cd59-1824-4c2c-8c9d-ce27c9f638cd', v_tenant, 'Triage', 'When the only evidence is a single rule match with no notes and no prior cases on the key, recommend inconclusive rather than confirmed.', 'Trial wording from the replay comparison: fewer over-escalations on thin evidence.', false, 2, v_now + (timestamp '2026-11-22T15:14:20.989079' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:21.244686' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAddition" e WHERE e."Guid" = '3762cd59-1824-4c2c-8c9d-ce27c9f638cd');

                            INSERT INTO "AskJoobyPromptAddition" ("Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT 'c798fb39-419c-4e2c-b637-20fb47dc25d4', v_tenant, 'case-analyst', 'Name the Case Workflow status in words, never by its number.', 'Analysts found status numbers in answers confusing.', false, 2, v_now + (timestamp '2026-11-22T15:14:21.081975' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:21.161002' - timestamp '2026-11-22T15:40:28'), 'Administrator', 1, v_now + (timestamp '2026-11-22T15:14:21.161002' - timestamp '2026-11-22T15:40:28'), 'Administrator'
                            WHERE NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAddition" e WHERE e."Guid" = 'c798fb39-419c-4e2c-b637-20fb47dc25d4');

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1), '9f0e7c07-8bb7-4536-8664-e94d39de5fa7', v_tenant, 'Narrative', 'Write every amount with its three letter currency code after the figure, for example 630 EUR, and never a currency symbol.', 'Regulator feedback: currency symbols were ambiguous in exported narratives.', true, 1, 1, NULL, 'First wording agreed with compliance.', v_now + (timestamp '2026-11-22T15:13:06.901787' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' AND e."Version" = 1);

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1), '9f0e7c07-8bb7-4536-8664-e94d39de5fa7', v_tenant, 'Narrative', 'Write every amount with its three letter currency code after the figure, for example 630 EUR, never a currency symbol, and round to whole units unless the cents matter to the pattern.', 'Regulator feedback: currency symbols were ambiguous in exported narratives.', true, 2, 1, NULL, 'Compliance asked for rounding as well.', v_now + (timestamp '2026-11-22T15:14:20.711492' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' AND e."Version" = 2);

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1), '9f0e7c07-8bb7-4536-8664-e94d39de5fa7', v_tenant, 'Narrative', 'Write every amount with its three letter currency code after the figure, for example 630 EUR, and never a currency symbol.', 'Regulator feedback: currency symbols were ambiguous in exported narratives.', true, 3, 3, 1, 'Rounding hid a structuring pattern just under a threshold; back to the first wording.', v_now + (timestamp '2026-11-22T15:14:20.9009' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' AND e."Version" = 3);

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '3762cd59-1824-4c2c-8c9d-ce27c9f638cd' ORDER BY p."Id" LIMIT 1), '3762cd59-1824-4c2c-8c9d-ce27c9f638cd', v_tenant, 'Triage', 'When the only evidence is a single rule match with no notes and no prior cases on the key, recommend inconclusive rather than confirmed.', 'Trial wording from the replay comparison: fewer over-escalations on thin evidence.', true, 1, 1, NULL, 'Trial for one replay comparison.', v_now + (timestamp '2026-11-22T15:14:21.016706' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '3762cd59-1824-4c2c-8c9d-ce27c9f638cd' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = '3762cd59-1824-4c2c-8c9d-ce27c9f638cd' AND e."Version" = 1);

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = 'c798fb39-419c-4e2c-b637-20fb47dc25d4' ORDER BY p."Id" LIMIT 1), 'c798fb39-419c-4e2c-b637-20fb47dc25d4', v_tenant, 'case-analyst', 'Name the Case Workflow status in words, never by its number.', 'Analysts found status numbers in answers confusing.', true, 1, 1, NULL, 'Requested in the analyst review.', v_now + (timestamp '2026-11-22T15:14:21.083925' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = 'c798fb39-419c-4e2c-b637-20fb47dc25d4' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = 'c798fb39-419c-4e2c-b637-20fb47dc25d4' AND e."Version" = 1);

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = 'c798fb39-419c-4e2c-b637-20fb47dc25d4' ORDER BY p."Id" LIMIT 1), 'c798fb39-419c-4e2c-b637-20fb47dc25d4', v_tenant, 'case-analyst', 'Name the Case Workflow status in words, never by its number.', 'Analysts found status numbers in answers confusing.', false, 2, 2, NULL, 'The specialist prompt now does this itself.', v_now + (timestamp '2026-11-22T15:14:21.189972' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = 'c798fb39-419c-4e2c-b637-20fb47dc25d4' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = 'c798fb39-419c-4e2c-b637-20fb47dc25d4' AND e."Version" = 2);

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '3762cd59-1824-4c2c-8c9d-ce27c9f638cd' ORDER BY p."Id" LIMIT 1), '3762cd59-1824-4c2c-8c9d-ce27c9f638cd', v_tenant, 'Triage', 'When the only evidence is a single rule match with no notes and no prior cases on the key, recommend inconclusive rather than confirmed.', 'Trial wording from the replay comparison: fewer over-escalations on thin evidence.', false, 2, 1, NULL, 'Trial over: switched off until the replay comparison is reviewed.', v_now + (timestamp '2026-11-22T15:14:21.252676' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '3762cd59-1824-4c2c-8c9d-ce27c9f638cd' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = '3762cd59-1824-4c2c-8c9d-ce27c9f638cd' AND e."Version" = 2);

                            INSERT INTO "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version", "ActionId", "RevertedFromVersion", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1), '9f0e7c07-8bb7-4536-8664-e94d39de5fa7', v_tenant, 'Narrative', 'Write every amount with its three letter currency code after the figure, for example 630 EUR, and never a currency symbol.', 'Regulator feedback: currency symbols were ambiguous in exported narratives.', false, 4, 1, NULL, 'Switched off for the demonstration data so that seeded answers stay comparable; switch on to try it.', v_now + (timestamp '2026-11-22T15:14:21.359765' - timestamp '2026-11-22T15:40:28'), 'Administrator', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "AskJoobyPromptAddition" p WHERE p."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "AskJoobyPromptAdditionVersion" e WHERE e."Guid" = '9f0e7c07-8bb7-4536-8664-e94d39de5fa7' AND e."Version" = 4);
                        END
                        $seed$;
                        """""");
        }

        private void SeedModelGovernance()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationFromExecution') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "ModelGovernanceRecord" e WHERE e."TenantRegistryId" = v_tenant) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "ModelGovernanceRecord" ("TenantRegistryId", "KindId", "ModelGuid", "Version", "OwnerUser", "IntendedPurpose", "RiskTierId", "HumanOversight", "NextReviewDate", "CreatedUser", "CreatedDate")
                            SELECT v_tenant, 1, pg_temp.seed_model_guid(), 1, 'Administrator', 'Monitors account transactions for fraud and money laundering typologies and raises cases for analyst review. It does not decline payments on its own except through the documented response elevation ranges.', 3, 'Every case is decided by an analyst; closes are reviewed by a second person through the decision review process.', v_now + (timestamp '2027-05-21T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:21.600612' - timestamp '2026-11-22T15:40:28')
                            WHERE NOT EXISTS (SELECT 1 FROM "ModelGovernanceRecord" e WHERE e."TenantRegistryId" = v_tenant AND e."KindId" = 1 AND e."ModelGuid" = pg_temp.seed_model_guid() AND e."Version" = 1);

                            INSERT INTO "ModelGovernanceRecord" ("TenantRegistryId", "KindId", "ModelGuid", "Version", "OwnerUser", "IntendedPurpose", "RiskTierId", "HumanOversight", "NextReviewDate", "CreatedUser", "CreatedDate")
                            SELECT v_tenant, 1, pg_temp.seed_model_guid(), 2, 'Supervisor', 'Monitors account transactions for fraud and money laundering typologies and raises cases for analyst review. It does not decline payments on its own except through the documented response elevation ranges.', 3, 'Every case is decided by an analyst; closes are reviewed by a second person through the decision review process. Rule changes go through approval and are backtested before activation.', v_now + (timestamp '2026-12-12T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:21.668809' - timestamp '2026-11-22T15:40:28')
                            WHERE NOT EXISTS (SELECT 1 FROM "ModelGovernanceRecord" e WHERE e."TenantRegistryId" = v_tenant AND e."KindId" = 1 AND e."ModelGuid" = pg_temp.seed_model_guid() AND e."Version" = 2);

                            INSERT INTO "ModelGovernanceRecord" ("TenantRegistryId", "KindId", "ModelGuid", "Version", "OwnerUser", "IntendedPurpose", "RiskTierId", "HumanOversight", "NextReviewDate", "CreatedUser", "CreatedDate")
                            SELECT v_tenant, 1, '5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91', 1, 'Administrator', 'The XML payload twin of the demonstration model, kept to show the same monitoring over ISO 20022 style messages.', 1, 'Demonstration only: no production traffic and no automated responses.', v_now + (timestamp '2026-11-08T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:21.688353' - timestamp '2026-11-22T15:40:28')
                            WHERE NOT EXISTS (SELECT 1 FROM "ModelGovernanceRecord" e WHERE e."TenantRegistryId" = v_tenant AND e."KindId" = 1 AND e."ModelGuid" = '5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91' AND e."Version" = 1);

                            INSERT INTO "ModelGovernanceRecord" ("TenantRegistryId", "KindId", "ModelGuid", "Version", "OwnerUser", "IntendedPurpose", "RiskTierId", "HumanOversight", "NextReviewDate", "CreatedUser", "CreatedDate")
                            SELECT v_tenant, 2, 'ac6d8875-b5fe-4e6e-8576-d4257cdc993d', 1, 'Reviewer', 'Scores each transaction for the likelihood of fraud from the trained FraudScore adaptation; the score feeds activation rules and case priority.', 2, 'The score never closes or confirms a case; analysts see it beside their own assessment, and drift is monitored against the training baseline.', v_now + (timestamp '2027-02-20T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:21.720601' - timestamp '2026-11-22T15:40:28')
                            WHERE NOT EXISTS (SELECT 1 FROM "ModelGovernanceRecord" e WHERE e."TenantRegistryId" = v_tenant AND e."KindId" = 2 AND e."ModelGuid" = 'ac6d8875-b5fe-4e6e-8576-d4257cdc993d' AND e."Version" = 1);
                        END
                        $seed$;
                        """""");
        }

        private void SeedEntityRiskRatings()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationFromExecution') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "EntityRiskRating" e WHERE e."TenantRegistryId" = v_tenant UNION ALL SELECT 1 FROM "EntityRiskRatingRequest" e WHERE e."TenantRegistryId" = v_tenant) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "EntityRiskRating" ("TenantRegistryId", "KeyName", "KeyValue", "Version", "TierId", "Score", "SourceId", "Reason", "ReviewByDate", "CreatedUser", "CreatedDate")
                            SELECT v_tenant, 'AccountId', 'ACC-441', 1, 3, 0.92, 2, 'Three confirmed fraud cases on this account in the last quarter and structured cash deposits under the reporting threshold.', v_now + (timestamp '2026-11-17T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:37.61861' - timestamp '2026-11-22T15:40:28')
                            WHERE NOT EXISTS (SELECT 1 FROM "EntityRiskRating" e WHERE e."TenantRegistryId" = v_tenant AND e."KeyName" = 'AccountId' AND e."KeyValue" = 'ACC-441' AND e."Version" = 1);

                            INSERT INTO "EntityRiskRatingRequest" ("Guid", "TenantRegistryId", "KeyName", "KeyValue", "TierId", "Score", "ReviewByDate", "Reason", "BasedOnVersion", "StateId", "ResultingVersion", "RequestedUser", "RequestedDate", "DecidedUser", "DecidedDate", "DecisionNote")
                            SELECT 'b1764ecb-a2cf-4b43-850d-7807f238b03e', v_tenant, 'AccountId', 'ACC-441', 3, 0.92, v_now + (timestamp '2026-11-17T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Three confirmed fraud cases on this account in the last quarter and structured cash deposits under the reporting threshold.', 0, 2, 1, 'Administrator', v_now + (timestamp '2026-11-22T15:14:36.312619' - timestamp '2026-11-22T15:40:28'), 'Reviewer', v_now + (timestamp '2026-11-22T15:14:37.555424' - timestamp '2026-11-22T15:40:28'), 'Agreed: the case history supports High.'
                            WHERE NOT EXISTS (SELECT 1 FROM "EntityRiskRatingRequest" e WHERE e."Guid" = 'b1764ecb-a2cf-4b43-850d-7807f238b03e');

                            INSERT INTO "EntityRiskRatingRequest" ("Guid", "TenantRegistryId", "KeyName", "KeyValue", "TierId", "Score", "ReviewByDate", "Reason", "BasedOnVersion", "StateId", "ResultingVersion", "RequestedUser", "RequestedDate", "DecidedUser", "DecidedDate", "DecisionNote")
                            SELECT 'c1f3baac-f16c-4c7d-b482-5c58a5b107c8', v_tenant, 'AccountId', 'ACC-778', 2, 0.55, v_now + (timestamp '2027-01-21T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Card payment billed abroad during a domestic device session; one case under supervisor review.', 0, 3, NULL, 'Administrator', v_now + (timestamp '2026-11-22T15:14:37.738897' - timestamp '2026-11-22T15:40:28'), 'Supervisor', v_now + (timestamp '2026-11-22T15:14:38.896857' - timestamp '2026-11-22T15:40:28'), 'Wait for the supervisor review of the open case before changing the tier.'
                            WHERE NOT EXISTS (SELECT 1 FROM "EntityRiskRatingRequest" e WHERE e."Guid" = 'c1f3baac-f16c-4c7d-b482-5c58a5b107c8');

                            INSERT INTO "EntityRiskRatingRequest" ("Guid", "TenantRegistryId", "KeyName", "KeyValue", "TierId", "Score", "ReviewByDate", "Reason", "BasedOnVersion", "StateId", "ResultingVersion", "RequestedUser", "RequestedDate", "DecidedUser", "DecidedDate", "DecisionNote")
                            SELECT '6dbbd3ae-1442-4cc4-b813-33bfd1f3ac3a', v_tenant, 'AccountId', 'ACC-915', 3, 0.8, v_now + (timestamp '2027-02-20T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Linked to ACC-441 by shared beneficiary; proposing High pending review.', 0, 1, NULL, 'Administrator', v_now + (timestamp '2026-11-22T15:14:38.952541' - timestamp '2026-11-22T15:40:28'), NULL, NULL, NULL
                            WHERE NOT EXISTS (SELECT 1 FROM "EntityRiskRatingRequest" e WHERE e."Guid" = '6dbbd3ae-1442-4cc4-b813-33bfd1f3ac3a');

                            INSERT INTO "EntityRiskRatingRequest" ("Guid", "TenantRegistryId", "KeyName", "KeyValue", "TierId", "Score", "ReviewByDate", "Reason", "BasedOnVersion", "StateId", "ResultingVersion", "RequestedUser", "RequestedDate", "DecidedUser", "DecidedDate", "DecisionNote")
                            SELECT 'bcb945fb-258d-4c8e-875a-7b39e37c75fe', v_tenant, 'AccountId', 'ACC-102', 1, 0.1, v_now + (timestamp '2027-11-22T00:00:00' - timestamp '2026-11-22T15:40:28'), 'Long-standing salary account, no cases in two years.', 0, 4, NULL, 'Administrator', v_now + (timestamp '2026-11-22T15:14:38.971767' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:14:39.017061' - timestamp '2026-11-22T15:40:28'), NULL
                            WHERE NOT EXISTS (SELECT 1 FROM "EntityRiskRatingRequest" e WHERE e."Guid" = 'bcb945fb-258d-4c8e-875a-7b39e37c75fe');
                        END
                        $seed$;
                        """""");
        }

        private void SeedWorkingCalendarHolidays()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationFromExecution') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "WorkingCalendarHoliday" e JOIN "WorkingCalendar" w ON w."Id" = e."WorkingCalendarId" WHERE w."TenantRegistryId" = v_tenant) THEN
                                RETURN;
                            END IF;

                            INSERT INTO "WorkingCalendarHoliday" ("WorkingCalendarId", "HolidayDate", "Name", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1), '2026-12-25', 'Christmas Day', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "WorkingCalendarHoliday" e WHERE e."WorkingCalendarId" = (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) AND e."HolidayDate" = '2026-12-25');

                            INSERT INTO "WorkingCalendarHoliday" ("WorkingCalendarId", "HolidayDate", "Name", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1), '2026-12-26', 'Boxing Day', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "WorkingCalendarHoliday" e WHERE e."WorkingCalendarId" = (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) AND e."HolidayDate" = '2026-12-26');

                            INSERT INTO "WorkingCalendarHoliday" ("WorkingCalendarId", "HolidayDate", "Name", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1), '2027-01-01', 'New Year''s Day', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "WorkingCalendarHoliday" e WHERE e."WorkingCalendarId" = (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) AND e."HolidayDate" = '2027-01-01');

                            INSERT INTO "WorkingCalendarHoliday" ("WorkingCalendarId", "HolidayDate", "Name", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1), '2027-04-02', 'Good Friday', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "WorkingCalendarHoliday" e WHERE e."WorkingCalendarId" = (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) AND e."HolidayDate" = '2027-04-02');

                            INSERT INTO "WorkingCalendarHoliday" ("WorkingCalendarId", "HolidayDate", "Name", "Deleted", "DeletedDate", "DeletedUser")
                            SELECT (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1), '2027-04-05', 'Easter Monday', 0, NULL, NULL
                            WHERE (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "WorkingCalendarHoliday" e WHERE e."WorkingCalendarId" = (SELECT p."Id" FROM "WorkingCalendar" p WHERE p."TenantRegistryId" = v_tenant AND coalesce(p."Deleted", 0) = 0 ORDER BY p."Id" LIMIT 1) AND e."HolidayDate" = '2027-04-05');
                        END
                        $seed$;
                        """""");
        }

        private void SeedSavedJournalViews()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationFromExecution') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "CaseKeyJournalReplay" e JOIN "Case" c ON c."Id" = e."CaseId" JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant)) THEN
                                RETURN;
                            END IF;

                            IF pg_temp.seed_workflow_id() IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationFromExecution', 'The example case workflow of the target model could not be resolved.');
                                RETURN;
                            END IF;

                            INSERT INTO "CaseKeyJournalReplay" ("Guid", "CaseId", "Name", "Days", "MergeJson", "FilterJson", "CreatedUser", "CreatedDate", "Deleted", "DeletedUser", "DeletedDate", "LimitKmh", "MinimumKilometres", "ImpossibleOnly", "ShowAll", "Lens")
                            SELECT '45ed6114-2e0b-4fd5-97f1-d062a2ce70bf', (SELECT c."Id" FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND coalesce(w."Deleted", 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name() AND c."CaseKey" = 'AccountId' AND c."CaseKeyValue" = 'ACC-S0020') c WHERE c.ordinal = 35), 'Last 30 days: impossible journeys only', 30, NULL, NULL, 'Administrator', v_now + (timestamp '2026-11-22T15:19:37.183903' - timestamp '2026-11-22T15:40:28'), 0, NULL, NULL, 900, 100, 1, 0, NULL
                            WHERE (SELECT c."Id" FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND coalesce(w."Deleted", 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name() AND c."CaseKey" = 'AccountId' AND c."CaseKeyValue" = 'ACC-S0020') c WHERE c.ordinal = 35) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "CaseKeyJournalReplay" e WHERE e."Guid" = '45ed6114-2e0b-4fd5-97f1-d062a2ce70bf');

                            INSERT INTO "CaseKeyJournalReplay" ("Guid", "CaseId", "Name", "Days", "MergeJson", "FilterJson", "CreatedUser", "CreatedDate", "Deleted", "DeletedUser", "DeletedDate", "LimitKmh", "MinimumKilometres", "ImpossibleOnly", "ShowAll", "Lens")
                            SELECT '8edba755-552d-4e55-bec3-74c739f13d47', (SELECT c."Id" FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND coalesce(w."Deleted", 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name() AND c."CaseKey" = 'AccountId' AND c."CaseKeyValue" = 'ACC-S0020') c WHERE c.ordinal = 35), 'Whole quarter, every movement', 90, NULL, NULL, 'Administrator', v_now + (timestamp '2026-11-22T15:19:37.274736' - timestamp '2026-11-22T15:40:28'), 0, NULL, NULL, 900, 50, 0, 1, NULL
                            WHERE (SELECT c."Id" FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND coalesce(w."Deleted", 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name() AND c."CaseKey" = 'AccountId' AND c."CaseKeyValue" = 'ACC-S0020') c WHERE c.ordinal = 35) IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "CaseKeyJournalReplay" e WHERE e."Guid" = '8edba755-552d-4e55-bec3-74c739f13d47');
                        END
                        $seed$;
                        """""");
        }

        private void SeedRuleBacktests()
        {
            Execute.Sql(""""""
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationFromExecution') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "EntityAnalysisModelBacktestInstance" e WHERE e."TenantRegistryId" = v_tenant AND e."RuleType" = 'ActivationRule') THEN
                                RETURN;
                            END IF;

                            INSERT INTO "EntityAnalysisModelBacktestInstance" ("Guid", "TenantRegistryId", "EntityAnalysisModelId", "RuleType", "RuleId", "Request", "Status", "Scanned", "Evaluated", "Progress", "Result", "CreatedDate", "CreatedUser", "StartedDate", "CompletedDate", "HeartbeatDate", "Deleted")
                            SELECT '99bc569f-22f9-44f4-8090-3adbe3f0b400', v_tenant, m."Id", 'ActivationRule', r."Id",
                                   '{"Limit": 100000, "RuleText": "If (Payload.AmountEUR > 9000) Then\n    Return True\nEnd If\nReturn False", "RuleType": "ActivationRule", "ClassJson": "{\"condition\": \"AND\", \"rules\": [{\"id\": \"Tag.ConfirmedFraud\", \"operator\": \"equal\", \"value\": \"True\"}]}", "FilterJson": null, "SampleSize": 10, "FilterRuleText": null}'::jsonb || jsonb_build_object('EntityAnalysisModelId', m."Id", 'From', to_char(v_now + (timestamp '2025-11-22 15:18:01.003251' - timestamp '2026-11-22 15:40:28'), 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"'), 'To', to_char(v_now + (timestamp '2026-11-22 15:18:01.003251' - timestamp '2026-11-22 15:40:28'), 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"')),
                                   3, 26535, 26535, 1,
                                   (SELECT jsonb_object_agg(f.key, CASE
                                               WHEN f.key = 'LatestReferenceDate' THEN coalesce((SELECT to_jsonb(to_char(max(a."ReferenceDate"), 'YYYY-MM-DD"T"HH24:MI:SS')) FROM "Archive" a WHERE a."EntityAnalysisModelId" = m."Id"), f.value)
                                               WHEN f.key LIKE '%Samples' AND f.key <> 'ErrorSamples' AND jsonb_typeof(f.value) = 'array' THEN
                                                   (SELECT coalesce(jsonb_agg(s.item || jsonb_build_object('EntityAnalysisModelInstanceEntryGuid', a."EntityAnalysisModelInstanceEntryGuid", 'ReferenceDate', to_char(a."ReferenceDate", 'YYYY-MM-DD"T"HH24:MI:SS')) ORDER BY s.position), '[]'::jsonb)
                                                    FROM jsonb_array_elements(f.value) WITH ORDINALITY AS s(item, position)
                                                    JOIN LATERAL (SELECT x."EntityAnalysisModelInstanceEntryGuid", x."ReferenceDate" FROM "Archive" x WHERE x."EntityAnalysisModelId" = m."Id" AND x."EntryKeyValue" = s.item->>'EntryKeyValue' ORDER BY x."Id" LIMIT 1) a ON true)
                                               ELSE f.value END)
                                    FROM jsonb_each('{"Fired": 172, "Aborted": false, "Scanned": 26535, "NotFired": 26363, "Evaluated": 26535, "Positives": 332, "AbortReason": null, "FilteredOut": 0, "ClassDefined": true, "ErrorSamples": [], "FilterErrors": 0, "LimitReached": false, "TagsInSample": {"FalsePositive": 601, "ConfirmedFraud": 332}, "RuntimeErrors": 0, "TrueNegatives": 26116, "TruePositives": 85, "FalseNegatives": 247, "FalsePositives": 87, "LatestReferenceDate": "2026-11-22T10:55:00", "TruePositiveSamples": [{"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-24562", "ReferenceDate": "2026-11-12T18:53:04", "EntityAnalysisModelInstanceEntryGuid": "39f67626-b586-483a-aaae-4ad6eff485c8"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-24287", "ReferenceDate": "2026-11-09T04:15:03", "EntityAnalysisModelInstanceEntryGuid": "f1f592a4-d5bc-48fd-8859-49f29fa14598"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-23849", "ReferenceDate": "2026-11-03T06:40:20", "EntityAnalysisModelInstanceEntryGuid": "6ec528ec-4dc3-4fdd-8343-3ed57e48be45"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-23396", "ReferenceDate": "2026-10-26T19:33:35", "EntityAnalysisModelInstanceEntryGuid": "a67b4561-66d5-4940-9ce9-ac9f10563227"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22949", "ReferenceDate": "2026-10-19T15:09:28", "EntityAnalysisModelInstanceEntryGuid": "20ea8816-0d98-470e-ab97-142477d2641c"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22386", "ReferenceDate": "2026-10-11T20:40:28", "EntityAnalysisModelInstanceEntryGuid": "49c5c2e9-68c2-43c5-b0d2-617b9389a4dc"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22268", "ReferenceDate": "2026-10-10T04:03:48", "EntityAnalysisModelInstanceEntryGuid": "a3cd2764-d9a0-4dde-8fc8-a5b1c46fba40"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22228", "ReferenceDate": "2026-10-08T23:56:00", "EntityAnalysisModelInstanceEntryGuid": "0508eeaa-4926-4582-b8f4-74414edef9d7"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-21419", "ReferenceDate": "2026-09-28T07:07:07", "EntityAnalysisModelInstanceEntryGuid": "88c360a4-d0b9-4064-8661-d4fd2df2908e"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-20881", "ReferenceDate": "2026-09-20T04:21:44", "EntityAnalysisModelInstanceEntryGuid": "3ed0f59e-ec18-418e-a182-c593120bc24d"}], "DurationMicroseconds": 68226, "FalseNegativeSamples": [{"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-25130", "ReferenceDate": "2026-11-20T22:35:02", "EntityAnalysisModelInstanceEntryGuid": "67cae9b3-4985-4b52-b23a-bf0291d64bd4"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24778", "ReferenceDate": "2026-11-16T02:10:00", "EntityAnalysisModelInstanceEntryGuid": "0b44ed82-0a75-4dc5-8355-eaaee3b4a820"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24655", "ReferenceDate": "2026-11-14T14:00:14", "EntityAnalysisModelInstanceEntryGuid": "9cf93029-9c0d-4c6f-a8f6-24bd5bc96531"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24679", "ReferenceDate": "2026-11-14T13:16:55", "EntityAnalysisModelInstanceEntryGuid": "c41c7bb9-ac78-428d-b693-243ac2ea92ff"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24445", "ReferenceDate": "2026-11-10T13:17:20", "EntityAnalysisModelInstanceEntryGuid": "fae5d0a5-c8ad-4133-b2e2-0e37f680d6a3"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24096", "ReferenceDate": "2026-11-06T10:05:33", "EntityAnalysisModelInstanceEntryGuid": "bef10234-84f1-447d-80aa-5da1cfeb3ef6"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24056", "ReferenceDate": "2026-11-05T14:33:40", "EntityAnalysisModelInstanceEntryGuid": "65ed79e4-2975-4281-9b90-22c0228cd757"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-23996", "ReferenceDate": "2026-11-05T05:03:14", "EntityAnalysisModelInstanceEntryGuid": "7f2da8e3-695f-4d50-8c94-9500ebf8fcd6"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-23995", "ReferenceDate": "2026-11-04T22:29:18", "EntityAnalysisModelInstanceEntryGuid": "21513fd7-fa11-43ab-8194-11edacf55ee9"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24016", "ReferenceDate": "2026-11-04T16:31:10", "EntityAnalysisModelInstanceEntryGuid": "97dfbdc0-c677-489a-99df-ea252fcb21de"}], "FalsePositiveSamples": [{"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "EXE-24809", "ReferenceDate": "2026-11-17T00:13:04", "EntityAnalysisModelInstanceEntryGuid": "d580cdf7-0d51-4c33-bc39-5d3800d714fb"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-VOL-580", "ReferenceDate": "2026-11-16T15:25:00", "EntityAnalysisModelInstanceEntryGuid": "a1c88f0a-cc97-45a2-a1a6-1e953326d5a8"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "EXE-24682", "ReferenceDate": "2026-11-14T11:59:53", "EntityAnalysisModelInstanceEntryGuid": "7703dfad-e1d7-4f05-a978-203b05dffce1"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "DEMO-88-OUT", "ReferenceDate": "2026-11-13T19:54:00", "EntityAnalysisModelInstanceEntryGuid": "abaed221-1fbd-4aaa-84a7-a94307518c19"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "DEMO-77-OUT", "ReferenceDate": "2026-11-12T23:59:00", "EntityAnalysisModelInstanceEntryGuid": "83160aa3-7672-4946-888c-47182fc7ac9d"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "DEMO-02-OUT-2", "ReferenceDate": "2026-11-12T21:56:00", "EntityAnalysisModelInstanceEntryGuid": "1441bdab-623c-4eac-a306-2b3c735c2974"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "DEMO-02-OUT-1", "ReferenceDate": "2026-11-12T21:43:00", "EntityAnalysisModelInstanceEntryGuid": "5f0ad4c8-48ff-4a21-87e7-84368c65ac1d"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "DEMO-441-P2P", "ReferenceDate": "2026-11-12T21:08:55", "EntityAnalysisModelInstanceEntryGuid": "f94c162d-383b-49ce-965f-da1c76304551"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "DEMO-102-OUT", "ReferenceDate": "2026-11-12T21:08:02", "EntityAnalysisModelInstanceEntryGuid": "f0e7dbb9-3530-4868-91f5-d5b4e2b21f26"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-VOL-68", "ReferenceDate": "2026-11-12T16:25:00", "EntityAnalysisModelInstanceEntryGuid": "d08aa64d-5676-4e0f-abe9-f27a3585b182"}], "EarliestReferenceDate": "2025-11-22T15:21:09"}'::jsonb) f),
                                   v_now + (timestamp '2026-11-22T15:18:01.09015' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:18:01.263047' - timestamp '2026-11-22T15:40:28'), v_now + (timestamp '2026-11-22T15:18:02.478296' - timestamp '2026-11-22T15:40:28'), v_now + (timestamp '2026-11-22T15:18:02.478296' - timestamp '2026-11-22T15:40:28'), 0
                            FROM "EntityAnalysisModel" m
                            JOIN "EntityAnalysisModelActivationRule" r ON r."EntityAnalysisModelId" = m."Id" AND r."Name" = 'MuleRingFanOut' AND coalesce(r."Deleted", 0) = 0
                            WHERE m."Guid" = pg_temp.seed_model_guid() AND coalesce(m."Deleted", 0) = 0
                              AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelBacktestInstance" e WHERE e."Guid" = '99bc569f-22f9-44f4-8090-3adbe3f0b400');

                            INSERT INTO "EntityAnalysisModelBacktestInstance" ("Guid", "TenantRegistryId", "EntityAnalysisModelId", "RuleType", "RuleId", "Request", "Status", "Scanned", "Evaluated", "Progress", "Result", "CreatedDate", "CreatedUser", "StartedDate", "CompletedDate", "HeartbeatDate", "Deleted")
                            SELECT '279bb9a8-0958-40ce-a1d1-a0911166c063', v_tenant, m."Id", 'ActivationRule', r."Id",
                                   '{"Limit": 100000, "RuleText": "If (Payload.AmountEUR > 5000) Then\n    Return True\nEnd If\nReturn False", "RuleType": "ActivationRule", "ClassJson": "{\"condition\": \"AND\", \"rules\": [{\"id\": \"Tag.ConfirmedFraud\", \"operator\": \"equal\", \"value\": \"True\"}]}", "FilterJson": null, "SampleSize": 10, "FilterRuleText": null}'::jsonb || jsonb_build_object('EntityAnalysisModelId', m."Id", 'From', to_char(v_now + (timestamp '2025-11-22 15:18:01.174425' - timestamp '2026-11-22 15:40:28'), 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"'), 'To', to_char(v_now + (timestamp '2026-11-22 15:18:01.174425' - timestamp '2026-11-22 15:40:28'), 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"')),
                                   3, 26535, 26535, 1,
                                   (SELECT jsonb_object_agg(f.key, CASE
                                               WHEN f.key = 'LatestReferenceDate' THEN coalesce((SELECT to_jsonb(to_char(max(a."ReferenceDate"), 'YYYY-MM-DD"T"HH24:MI:SS')) FROM "Archive" a WHERE a."EntityAnalysisModelId" = m."Id"), f.value)
                                               WHEN f.key LIKE '%Samples' AND f.key <> 'ErrorSamples' AND jsonb_typeof(f.value) = 'array' THEN
                                                   (SELECT coalesce(jsonb_agg(s.item || jsonb_build_object('EntityAnalysisModelInstanceEntryGuid', a."EntityAnalysisModelInstanceEntryGuid", 'ReferenceDate', to_char(a."ReferenceDate", 'YYYY-MM-DD"T"HH24:MI:SS')) ORDER BY s.position), '[]'::jsonb)
                                                    FROM jsonb_array_elements(f.value) WITH ORDINALITY AS s(item, position)
                                                    JOIN LATERAL (SELECT x."EntityAnalysisModelInstanceEntryGuid", x."ReferenceDate" FROM "Archive" x WHERE x."EntityAnalysisModelId" = m."Id" AND x."EntryKeyValue" = s.item->>'EntryKeyValue' ORDER BY x."Id" LIMIT 1) a ON true)
                                               ELSE f.value END)
                                    FROM jsonb_each('{"Fired": 652, "Aborted": false, "Scanned": 26535, "NotFired": 25883, "Evaluated": 26535, "Positives": 332, "AbortReason": null, "FilteredOut": 0, "ClassDefined": true, "ErrorSamples": [], "FilterErrors": 0, "LimitReached": false, "TagsInSample": {"FalsePositive": 601, "ConfirmedFraud": 332}, "RuntimeErrors": 0, "TrueNegatives": 25636, "TruePositives": 85, "FalseNegatives": 247, "FalsePositives": 567, "LatestReferenceDate": "2026-11-22T10:55:00", "TruePositiveSamples": [{"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-24562", "ReferenceDate": "2026-11-12T18:53:04", "EntityAnalysisModelInstanceEntryGuid": "39f67626-b586-483a-aaae-4ad6eff485c8"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-24287", "ReferenceDate": "2026-11-09T04:15:03", "EntityAnalysisModelInstanceEntryGuid": "f1f592a4-d5bc-48fd-8859-49f29fa14598"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-23849", "ReferenceDate": "2026-11-03T06:40:20", "EntityAnalysisModelInstanceEntryGuid": "6ec528ec-4dc3-4fdd-8343-3ed57e48be45"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-23396", "ReferenceDate": "2026-10-26T19:33:35", "EntityAnalysisModelInstanceEntryGuid": "a67b4561-66d5-4940-9ce9-ac9f10563227"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22949", "ReferenceDate": "2026-10-19T15:09:28", "EntityAnalysisModelInstanceEntryGuid": "20ea8816-0d98-470e-ab97-142477d2641c"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22386", "ReferenceDate": "2026-10-11T20:40:28", "EntityAnalysisModelInstanceEntryGuid": "49c5c2e9-68c2-43c5-b0d2-617b9389a4dc"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22268", "ReferenceDate": "2026-10-10T04:03:48", "EntityAnalysisModelInstanceEntryGuid": "a3cd2764-d9a0-4dde-8fc8-a5b1c46fba40"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-22228", "ReferenceDate": "2026-10-08T23:56:00", "EntityAnalysisModelInstanceEntryGuid": "0508eeaa-4926-4582-b8f4-74414edef9d7"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-21419", "ReferenceDate": "2026-09-28T07:07:07", "EntityAnalysisModelInstanceEntryGuid": "88c360a4-d0b9-4064-8661-d4fd2df2908e"}, {"Error": null, "Fired": true, "Positive": true, "EntryKeyValue": "EXE-20881", "ReferenceDate": "2026-09-20T04:21:44", "EntityAnalysisModelInstanceEntryGuid": "3ed0f59e-ec18-418e-a182-c593120bc24d"}], "DurationMicroseconds": 53657, "FalseNegativeSamples": [{"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-25130", "ReferenceDate": "2026-11-20T22:35:02", "EntityAnalysisModelInstanceEntryGuid": "67cae9b3-4985-4b52-b23a-bf0291d64bd4"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24778", "ReferenceDate": "2026-11-16T02:10:00", "EntityAnalysisModelInstanceEntryGuid": "0b44ed82-0a75-4dc5-8355-eaaee3b4a820"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24655", "ReferenceDate": "2026-11-14T14:00:14", "EntityAnalysisModelInstanceEntryGuid": "9cf93029-9c0d-4c6f-a8f6-24bd5bc96531"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24679", "ReferenceDate": "2026-11-14T13:16:55", "EntityAnalysisModelInstanceEntryGuid": "c41c7bb9-ac78-428d-b693-243ac2ea92ff"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24445", "ReferenceDate": "2026-11-10T13:17:20", "EntityAnalysisModelInstanceEntryGuid": "fae5d0a5-c8ad-4133-b2e2-0e37f680d6a3"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24096", "ReferenceDate": "2026-11-06T10:05:33", "EntityAnalysisModelInstanceEntryGuid": "bef10234-84f1-447d-80aa-5da1cfeb3ef6"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24056", "ReferenceDate": "2026-11-05T14:33:40", "EntityAnalysisModelInstanceEntryGuid": "65ed79e4-2975-4281-9b90-22c0228cd757"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-23996", "ReferenceDate": "2026-11-05T05:03:14", "EntityAnalysisModelInstanceEntryGuid": "7f2da8e3-695f-4d50-8c94-9500ebf8fcd6"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-23995", "ReferenceDate": "2026-11-04T22:29:18", "EntityAnalysisModelInstanceEntryGuid": "21513fd7-fa11-43ab-8194-11edacf55ee9"}, {"Error": null, "Fired": false, "Positive": true, "EntryKeyValue": "EXE-24016", "ReferenceDate": "2026-11-04T16:31:10", "EntityAnalysisModelInstanceEntryGuid": "97dfbdc0-c677-489a-99df-ea252fcb21de"}], "FalsePositiveSamples": [{"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-ED-FUTURE-CREATED-1", "ReferenceDate": "2026-11-22T10:55:00", "EntityAnalysisModelInstanceEntryGuid": "bbdba2ea-2735-41ca-89cc-221110900276"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-SL-ON-TRACK-2", "ReferenceDate": "2026-11-22T09:55:00", "EntityAnalysisModelInstanceEntryGuid": "e7dd398f-85e1-4a4a-be79-fd24f411a862"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-SL-ON-TRACK-1", "ReferenceDate": "2026-11-22T09:55:00", "EntityAnalysisModelInstanceEntryGuid": "3468b0e2-cba7-4f3f-88de-c723992258cb"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-OPEN-FRESH-4", "ReferenceDate": "2026-11-22T09:55:00", "EntityAnalysisModelInstanceEntryGuid": "d2b13968-001c-4e41-8e1d-fb37843eecda"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-OPEN-FRESH-3", "ReferenceDate": "2026-11-22T09:55:00", "EntityAnalysisModelInstanceEntryGuid": "e6b357c6-645e-496e-9b0d-a242aae455a3"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-DI-T2-SOON-1", "ReferenceDate": "2026-11-22T04:55:00", "EntityAnalysisModelInstanceEntryGuid": "61d967ee-86b3-4cce-b455-3dd6336e707d"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-PH-REFUSED-1", "ReferenceDate": "2026-11-22T04:55:00", "EntityAnalysisModelInstanceEntryGuid": "37d9f9e7-5fa4-4a50-a28a-e2a9fc5f2916"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-TR-OVERRIDDEN-1", "ReferenceDate": "2026-11-22T04:55:00", "EntityAnalysisModelInstanceEntryGuid": "a21b93b5-e262-4332-b74c-8a35bc809203"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-TG-VOCABULARY-1", "ReferenceDate": "2026-11-22T04:55:00", "EntityAnalysisModelInstanceEntryGuid": "2c27ca5e-ffaf-4a7f-a3c4-a45493af18b7"}, {"Error": null, "Fired": true, "Positive": false, "EntryKeyValue": "SMK-TXN-ED-KEY-EMOJI-1", "ReferenceDate": "2026-11-22T04:55:00", "EntityAnalysisModelInstanceEntryGuid": "ea741973-ec55-42e9-98b9-0e3553a7bdb5"}], "EarliestReferenceDate": "2025-11-22T15:21:09"}'::jsonb) f),
                                   v_now + (timestamp '2026-11-22T15:18:01.234193' - timestamp '2026-11-22T15:40:28'), 'Administrator', v_now + (timestamp '2026-11-22T15:18:02.487904' - timestamp '2026-11-22T15:40:28'), v_now + (timestamp '2026-11-22T15:18:03.534176' - timestamp '2026-11-22T15:40:28'), v_now + (timestamp '2026-11-22T15:18:03.534176' - timestamp '2026-11-22T15:40:28'), 0
                            FROM "EntityAnalysisModel" m
                            JOIN "EntityAnalysisModelActivationRule" r ON r."EntityAnalysisModelId" = m."Id" AND r."Name" = 'MuleRingFanOut' AND coalesce(r."Deleted", 0) = 0
                            WHERE m."Guid" = pg_temp.seed_model_guid() AND coalesce(m."Deleted", 0) = 0
                              AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelBacktestInstance" e WHERE e."Guid" = '279bb9a8-0958-40ce-a1d1-a0911166c063');
                        END
                        $seed$;
                        """""");
        }
    }
}
