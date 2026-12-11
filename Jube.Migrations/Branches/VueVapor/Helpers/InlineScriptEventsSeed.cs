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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using FluentMigrator;
    using Jube.Data.Seeding;

    public static class InlineScriptEventsSeed
    {
        public const string ModelGuid = "48a58c49-e820-73f8-0cef-8aa325e47965";
        public const string ModelName = "Inline Script Events (Demonstration)";
        public const string ScriptNamePrefix = "Event example: ";

        private const string ResourcePrefix = "InlineScriptEventExamples/";
        private const string CodeQuote = "$jube_inline_script_event_example$";

        private static readonly Dictionary<string, string> descriptions = new(StringComparer.Ordinal)
        {
            ["ActivationRuleSkipExample"] =
                "ActivationRuleEvent, Before. Skips every Activation Rule when the invocation is a reprocessing run.",
            ["ActivationRuleStaffVetoExample"] =
                "ActivationRuleEvent on VelocityDecline. Turns the match off when AccountType is Staff.",
            ["HoldSmallAmountExample"] =
                "HoldEvent. Vetoes the hold or decline stamp when CurrencyAmount is below 5.",
            ["ResponseElevationContentExample"] =
                "ResponseElevationEvent. Rewrites the content and redirect of an elevation of 5 or more.",
            ["ResponseElevationRangeTestAccountExample"] =
                "ResponseElevationRangeEvent. Names the range but skips its actions when AccountType is Test.",
            ["CustomerGroupCaseKeyExample"] =
                "PayloadEvent. Derives CustomerGroupId from AccountId as a report table property, which CustomerGroupReview uses as its Case Key.",
            ["GatewayRuleChannelExample"] =
                "GatewayRuleEvent. Turns the gateway match off when Channel is Internal, so the transaction is not scored.",
            ["InlineFunctionFallbackExample"] =
                "InlineFunctionEvent on AmountUsd. Supplies 0 when the function returns nothing.",
            ["SanctionAllowListExample"] =
                "SanctionEvent. Clears the sanctions distance for a business name on a cleared list.",
            ["SvirfdPrivateRangeExample"] =
                "SvirfdEvent, Before. Skips the IP intelligence lookup for a private address.",
            ["TtlCounterCeilingExample"] =
                "TtlCounterEvent on DeclinesByAccount. Caps the counter value read at 1000.",
            ["ParsedCurrencyExample"] =
                "StageEvent, Parse, After. Upper-cases Currency before anything reads it.",
            ["RequestEnvelopeExample"] =
                "RequestEvent. Unwraps a request sent as {\"envelope\":{\"body\":{...}}} before it is parsed.",
            ["SkipSanctionsForTrustedExample"] =
                "StageEvent, Sanctions, Before. Skips the whole Sanctions stage when Trusted is true.",
            ["StageTimingExample"] =
                "StageEvent, Gateway, Before and After. Times the Gateway stage through the invocation bag and adds GatewayMilliseconds.",
            ["ArchiveStampExample"] =
                "StageEvent, WriteResponse, Before. Adds RulesetVersion before the response and archive are written.",
            ["CompletedAuditExample"] =
                "StageEvent, BuildArchivePayload, After. Logs the outcome once the invocation has finished.",
            ["ErrorAlertExample"] =
                "ErrorEvent. Logs the exception when the pipeline fails.",
            ["AbstractionCalculationGuardExample"] =
                "AbstractionCalculationEvent. Replaces a result that is not a finite number with 0.",
            ["AbstractionRuleCapExample"] =
                "AbstractionRuleEvent on VolumeIn24h. Caps the aggregate at 50.",
            ["AdvancedAnalyticsPrecomputedExample"] =
                "AdvancedAnalyticsAdaptationEvent, Before. Uses PrecomputedScore in place of the model recall. Fires once a trained model is promoted on this model.",
            ["ExhaustiveAdaptationClampExample"] =
                "ExhaustiveAdaptationEvent. Clamps the score between 0 and 1. Fires once a trained model is promoted on this model.",
            ["HttpAdaptationLocalScoreExample"] =
                "HttpAdaptationEvent on DeviceRisk, Before. Supplies a local score and skips the HTTP call when CurrencyAmount is below 10.",
            ["ActivationWatcherCoarseLocationExample"] =
                "ActivationWatcherEvent. Rounds the position sent to the Watcher to one decimal place.",
            ["CreateCaseRekeyExample"] =
                "CreateCaseEvent. Vetoes the case for a Staff account, otherwise keys it on CustomerGroupId.",
            ["NotificationRerouteExample"] =
                "NotificationEvent. Sends the notification to RelationshipManagerEmail when the request carries one.",
            ["ProcessThresholdExample"] =
                "ProcessEvent. Vetoes a process start when the elevation is below 5. Fires once a rule on this model starts a process.",
            ["TtlCounterIncrementWeightExample"] =
                "TtlCounterIncrementEvent. Doubles the increment when Channel is CardNotPresent.",
            ["WebhookRegionExample"] =
                "WebhookEvent. Adds the Region of the request to the web hook address."
        };

        public static void Run(Migration migration)
        {
            migration.Execute.Sql(string.Join("\n", BuildSql()));
        }

        public static IReadOnlyList<string> BuildSql()
        {
            return
            [
                SeedAnchors.Sql, BuildHelperSql(), BuildCatalogueSql(), BuildModelSql(), BuildRegistrationSql(),
                SeedAnchors.Done("SeedInlineScriptEventsDemonstrationModel")
            ];
        }

        public static IReadOnlyList<(string Name, string Description, string Code)> Examples()
        {
            var assembly = typeof(InlineScriptEventsSeed).Assembly;

            return
            [
                .. assembly.GetManifestResourceNames()
                    .Select(resource => (Resource: resource, Path: resource.Replace('\\', '/')))
                    .Where(resource => resource.Path.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                    .OrderBy(resource => resource.Path, StringComparer.Ordinal)
                    .Select(resource =>
                    {
                        var className = Path.GetFileNameWithoutExtension(resource.Path);

                        using var stream = assembly.GetManifestResourceStream(resource.Resource);
                        using var reader = new StreamReader(stream!, Encoding.UTF8);

                        return (ScriptName(className), descriptions.GetValueOrDefault(className, className),
                            reader.ReadToEnd());
                    })
            ];
        }

        private static string ScriptName(string className)
        {
            var trimmed = className.EndsWith("Example", StringComparison.Ordinal) ? className[..^7] : className;

            return ScriptNamePrefix + Regex.Replace(trimmed, "(?<=[a-z0-9])(?=[A-Z])", " ");
        }

        private static string Literal(string value)
        {
            return "'" + value.Replace("'", "''") + "'";
        }

        private static string BuildHelperSql()
        {
            return $"""
                     CREATE OR REPLACE FUNCTION pg_temp.ise_guid(p_table text, p_key text)
                     RETURNS uuid LANGUAGE sql AS $f$
                         SELECT md5('jube-seed:' || p_table || ':{ModelName}:' || p_key)::uuid
                     $f$;

                     CREATE OR REPLACE FUNCTION pg_temp.ise_model()
                     RETURNS integer LANGUAGE sql AS $f$
                         SELECT m."Id" FROM "EntityAnalysisModel" m
                         WHERE m."Guid" = '{ModelGuid}' AND coalesce(m."Deleted", 0) = 0
                         ORDER BY m."Id" LIMIT 1
                     $f$;

                     CREATE OR REPLACE FUNCTION pg_temp.ise_tenant()
                     RETURNS integer LANGUAGE sql AS $f$
                         SELECT pg_temp.seed_tenant()
                     $f$;

                     CREATE OR REPLACE FUNCTION pg_temp.ise_row(p_table text, p_kind integer, p_key text, p_row jsonb)
                     RETURNS integer LANGUAGE plpgsql AS $f$
                     DECLARE
                         v_guid uuid := coalesce((p_row ->> 'Guid')::uuid, pg_temp.ise_guid(p_table, p_key));
                         v_row jsonb;
                         v_columns text;
                         v_id integer;
                     BEGIN
                         EXECUTE format('SELECT "Id" FROM %I WHERE "Guid" = $1 ORDER BY "Id" LIMIT 1', p_table)
                             INTO v_id USING v_guid;

                         IF v_id IS NOT NULL THEN
                             RETURN v_id;
                         END IF;

                         v_row := jsonb_build_object('Active', 1, 'Version', 1, 'CreatedUser', 'Administrator',
                                      'CreatedDate', now() at time zone 'utc')
                                  || p_row || jsonb_build_object('Guid', v_guid);

                         SELECT string_agg(quote_ident(c.column_name), ',' ORDER BY c.ordinal_position)
                         INTO v_columns
                         FROM information_schema.columns c
                         WHERE c.table_schema = current_schema() AND c.table_name = p_table AND c.column_name <> 'Id'
                           AND v_row ? c.column_name;

                         EXECUTE format('INSERT INTO %I (%s) SELECT %s FROM jsonb_populate_record(NULL::%I, $1) RETURNING "Id"',
                             p_table, v_columns, v_columns, p_table) INTO v_id USING v_row;

                         IF p_kind IS NOT NULL THEN
                             PERFORM pg_temp.seed_approval(m."TenantRegistryId", p_kind, v_id)
                             FROM "EntityAnalysisModel" m
                             WHERE m."Id" = pg_temp.ise_model();
                         END IF;

                         RETURN v_id;
                     END
                     $f$;
                     """;
        }

        private static string BuildCatalogueSql()
        {
            var sql = new StringBuilder();

            foreach (var (name, _, code) in Examples())
            {
                if (code.Contains(CodeQuote, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"{name} contains the quoting tag used to seed it.");
                }

                sql.Append("INSERT INTO \"EntityAnalysisInlineScript\" (\"Code\", \"Dependency\", \"Name\", \"CreatedDate\", \"LanguageId\")\n")
                    .Append("SELECT ").Append(CodeQuote).Append(code).Append(CodeQuote).Append(", '', ")
                    .Append(Literal(name)).Append(", now() at time zone 'utc', 2\n")
                    .Append("WHERE NOT EXISTS (SELECT 1 FROM \"EntityAnalysisInlineScript\" s WHERE s.\"Name\" = ")
                    .Append(Literal(name)).Append(");\n\n");
            }

            return sql.ToString();
        }

        private static string BuildRegistrationSql()
        {
            var sql = new StringBuilder();

            sql.Append("DO $seed$\nBEGIN\n    IF pg_temp.ise_model() IS NULL THEN\n        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedInlineScriptEventsDemonstrationModel', 'The Inline Script Events model could not be resolved.');\n        RETURN;\n    END IF;\n\n");

            foreach (var (name, description, _) in Examples())
            {
                sql.Append("    PERFORM pg_temp.ise_row('EntityAnalysisModelInlineScript', 7, ").Append(Literal(name))
                    .Append(", jsonb_build_object('EntityAnalysisModelId', pg_temp.ise_model(), 'Name', ")
                    .Append(Literal(name)).Append(", 'Description', ").Append(Literal(description))
                    .Append(", 'EntityAnalysisInlineScriptId', (SELECT min(s.\"Id\") FROM \"EntityAnalysisInlineScript\" s WHERE s.\"Name\" = ")
                    .Append(Literal(name)).Append(")));\n");
            }

            sql.Append("END\n$seed$;\n");

            return sql.ToString();
        }

        private static string BuildModelSql()
        {
            return $"""
                     DO $seed$
                     DECLARE
                         v_tenant integer := pg_temp.ise_tenant();
                         v_model integer;
                         v_workflow integer;
                         v_workflow_guid uuid := pg_temp.ise_guid('CaseWorkflow', 'Cases');
                         v_status_guid uuid := pg_temp.ise_guid('CaseWorkflowStatus', 'Cases:Review');
                         v_counter_guid uuid := pg_temp.ise_guid('EntityAnalysisModelTtlCounter', 'DeclinesByAccount');
                         v_role uuid;
                         v_field record;
                     BEGIN
                         IF v_tenant IS NULL THEN
                             PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedInlineScriptEventsDemonstrationModel', 'No live tenant.');
                             RETURN;
                         END IF;

                         IF EXISTS (SELECT 1 FROM "EntityAnalysisModel" m WHERE m."Guid" = '{ModelGuid}') THEN
                             RETURN;
                         END IF;

                         IF pg_temp.seed_in_use() THEN
                             PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedInlineScriptEventsDemonstrationModel', 'The database is in use, so a further demonstration model is not seeded.');
                             RETURN;
                         END IF;

                         IF EXISTS (SELECT 1 FROM "EntityAnalysisModel" m
                                    WHERE m."TenantRegistryId" = v_tenant AND m."Name" = '{ModelName}'
                                      AND coalesce(m."Deleted", 0) = 0) THEN
                             PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedInlineScriptEventsDemonstrationModel', 'A model of the name {ModelName} already exists in the tenant.');
                             RETURN;
                         END IF;

                         v_model := pg_temp.ise_row('EntityAnalysisModel', NULL, '{ModelName}', jsonb_build_object(
                             'Name', '{ModelName}', 'Guid', '{ModelGuid}',
                             'Description', 'Seeded demonstration. Every Inline Script event example from Jube.Sandbox is registered here against rules, counters and ranges named for it, so the events can be watched on a real invocation. Nothing else depends on this model.',
                             'TenantRegistryId', v_tenant,
                             'EntryXPath', '$.TxnId', 'EntryName', 'TxnId', 'EntryPayloadLocationTypeId', 1,
                             'ReferenceDateXPath', '$.TxnDateTime', 'ReferenceDateName', 'TxnDateTime',
                             'ReferenceDatePayloadLocationTypeId', 1,
                             'CacheFetchLimit', 100, 'CacheTtlInterval', 'd', 'CacheTtlIntervalValue', 7,
                             'MaxResponseElevation', 10, 'EnableResponseElevationLimit', 0,
                             'MaxActivationWatcherInterval', 'h', 'MaxActivationWatcherValue', 1,
                             'MaxActivationWatcherThreshold', 100, 'ActivationWatcherSample', 1,
                             'EnableCache', 1, 'EnableRdbmsArchive', 1, 'EnableTtlCounter', 1, 'EnableSanctionCache', 1,
                             'EnableActivationArchive', 1, 'EnableActivationWatcher', 1, 'EnableImplicitAsync', 0,
                             'EnableTrace', 0, 'EnableLogsInResponse', 0, 'EnableSampling', 0, 'EnableLogsInfo', 0,
                             'EnableLogsWarnThreshold', 0, 'EnableLogs', 0, 'EnablePayloadJObject', 1));

                         PERFORM pg_temp.seed_approval(v_tenant, 1, v_model);

                         FOR v_field IN
                             SELECT * FROM (VALUES
                                 (1, 'TxnId', 1, 0), (2, 'TxnDateTime', 4, 0), (3, 'AccountId', 1, 1),
                                 (4, 'AccountType', 1, 0), (5, 'Currency', 1, 0), (6, 'CurrencyAmount', 3, 0),
                                 (7, 'UsdRate', 3, 0), (8, 'Channel', 1, 0), (9, 'Trusted', 5, 0), (10, 'IP', 8, 0),
                                 (11, 'BusinessName', 1, 0), (12, 'PrecomputedScore', 3, 0),
                                 (13, 'RelationshipManagerEmail', 1, 0), (14, 'Region', 1, 0),
                                 (15, 'AccountLatitude', 6, 0), (16, 'AccountLongitude', 7, 0)
                             ) AS f(ordinal, name, data_type, search_key)
                         LOOP
                             PERFORM pg_temp.ise_row('EntityAnalysisModelRequestXpath', 6, v_field.name, jsonb_build_object(
                                 'EntityAnalysisModelId', v_model, 'Name', v_field.name, 'DataTypeId', v_field.data_type,
                                 'XPath', '$.' || v_field.name, 'SearchKey', v_field.search_key, 'ResponsePayload', 1,
                                 'ReportTable', v_field.search_key, 'EnableOverride', 0, 'Cache', 1,
                                 'CacheIndexId', v_field.ordinal, 'SearchKeyTtlInterval', 'd',
                                 'SearchKeyTtlIntervalValue', CASE WHEN v_field.search_key = 1 THEN 7 ELSE 1 END,
                                 'SearchKeyFetchLimit', 100));
                         END LOOP;

                         PERFORM pg_temp.ise_row('EntityAnalysisModelInlineFunction', 8, 'AmountUsd', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'AmountUsd',
                             'Description', 'CurrencyAmount at UsdRate. The InlineFunctionEvent example supplies 0 when the function returns nothing.',
                             'FunctionScript', 'Return Payload.CurrencyAmount * Payload.UsdRate', 'ReturnDataTypeId', 3,
                             'ResponsePayload', 1));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelGatewayRule', 9, 'AllTransactions', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'AllTransactions',
                             'Description', 'Matches every transaction with an amount. The GatewayRuleEvent example turns the match off for the Internal channel.',
                             'Priority', 0, 'MaxResponseElevation', 10, 'GatewaySample', 1, 'RuleScriptTypeId', 2,
                             'BuilderRuleScript', 'Return False',
                             'CoderRuleScript', E'If (Payload.CurrencyAmount > 0) Then\n    Return True\nEnd If\nReturn False'));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelSanction', 10, 'BusinessNameSanction', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'BusinessNameSanction',
                             'Description', 'Screens BusinessName. The SanctionEvent example clears the distance for a name on its cleared list.',
                             'MultipartStringDataName', 'BusinessName', 'Distance', 2, 'ResponsePayload', 1,
                             'CacheValue', 1, 'CacheInterval', 'h', 'AggregationTypeId', 2));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelSvirfd', 21, 'IP', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'IP', 'RequestXPathName', 'IP',
                             'Description', 'IP intelligence for IP. The SvirfdEvent example skips the lookup for a private address.',
                             'ResponsePayload', 1, 'ReportTable', 1, 'Locked', 0, 'Narrative', 1, 'Deleted', 0));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelTtlCounter', 13, 'DeclinesByAccount', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'DeclinesByAccount',
                             'Description', 'Counts large payments by account over a day. The TtlCounterEvent example caps the value read and the TtlCounterIncrementEvent example weights the increment.',
                             'TtlCounterInterval', 'd', 'TtlCounterValue', 1, 'ResponsePayload', 1,
                             'TtlCounterDataName', 'AccountId', 'OnlineAggregation', 0, 'EnableLiveForever', 0,
                             'ResolutionInterval', 'n', 'EnableSum', 0));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelAbstractionRule', 11, 'VolumeIn24h', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'VolumeIn24h',
                             'Description', 'Counts the transactions of the account over a day. The AbstractionRuleEvent example caps it at 50.',
                             'SearchKey', 'AccountId', 'Search', 1, 'SearchFunctionTypeId', 1, 'SearchInterval', 'd',
                             'SearchValue', 1, 'ResponsePayload', 1, 'ReportTable', 0, 'Offset', 0, 'OffsetTypeId', 1,
                             'OffsetValue', 0, 'RuleScriptTypeId', 2, 'IterationOrderId', 1,
                             'BuilderRuleScript', 'Return True', 'CoderRuleScript', 'Return True'));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelAbstractionRule', 11, 'CardNotPresentIn24h', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'CardNotPresentIn24h',
                             'Description', 'Counts the card not present transactions of the account over a day.',
                             'SearchKey', 'AccountId', 'Search', 1, 'SearchFunctionTypeId', 1, 'SearchInterval', 'd',
                             'SearchValue', 1, 'ResponsePayload', 1, 'ReportTable', 0, 'Offset', 0, 'OffsetTypeId', 1,
                             'OffsetValue', 0, 'RuleScriptTypeId', 2, 'IterationOrderId', 1,
                             'BuilderRuleScript', 'Return False',
                             'CoderRuleScript', E'If (Payload.Channel = "CardNotPresent") Then\n    Return True\nEnd If\nReturn False'));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelAbstractionRule', 11, 'IsCardNotPresent', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'IsCardNotPresent',
                             'Description', 'An Abstraction Rule with no search key, evaluated on the transaction alone, to show that AbstractionRuleEvent covers both kinds.',
                             'Search', 0, 'SearchFunctionTypeId', 1, 'SearchInterval', 'h', 'SearchValue', 1,
                             'ResponsePayload', 1, 'ReportTable', 0, 'Offset', 0, 'OffsetTypeId', 1, 'OffsetValue', 0,
                             'RuleScriptTypeId', 2, 'IterationOrderId', 1, 'BuilderRuleScript', 'Return False',
                             'CoderRuleScript', E'If (Payload.Channel = "CardNotPresent") Then\n    Return True\nEnd If\nReturn False'));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelAbstractionCalculation', 12, 'DeclineRatio', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'DeclineRatio',
                             'Description', 'Card not present share of the volume. The AbstractionCalculationEvent example replaces a result that is not a finite number with 0.',
                             'ResponsePayload', 1,
                             'FunctionScript', 'Return Abstraction.CardNotPresentIn24h / Abstraction.VolumeIn24h'));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelHttpAdaptation', 14, 'DeviceRisk', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'DeviceRisk',
                             'Description', 'Calls the mock scoring endpoint. The HttpAdaptationEvent example supplies a local score and skips the call for an amount below 10.',
                             'ResponsePayload', 1,
                             'HttpEndpoint', '/api/MockHttpAdaptation/BayesianNetworkBootstrapStrength'));

                         v_workflow := pg_temp.ise_row('CaseWorkflow', NULL, 'Cases', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', '{ModelName} Cases',
                             'Description', 'Cases raised by the Inline Script Events demonstration model.',
                             'EnableVisualisation', 0, 'TypologySeverityId', 3, 'RiskQaSampleRate', 0.1,
                             'FirstViewTargetMinutes', 240, 'FirstViewTargetInterval', 'h', 'FirstViewTargetValue', 4,
                             'OwnershipTargetMinutes', 480, 'OwnershipTargetInterval', 'h', 'OwnershipTargetValue', 8,
                             'ResolutionTargetMinutes', 2880, 'ResolutionTargetInterval', 'd', 'ResolutionTargetValue', 2,
                             'DailyGoal', 15, 'EnableNarrative', 0, 'EnableGraph', 0));

                         PERFORM pg_temp.ise_row('CaseWorkflowStatus', NULL, 'Cases:Review', jsonb_build_object(
                             'CaseWorkflowId', v_workflow, 'Name', 'Review', 'Priority', 5, 'ForeColor', '#260080',
                             'BackColor', '#abc8f7', 'OutcomeId', 0, 'MaxDwellMinutes', 1440, 'MaxDwellInterval', 'd', 'MaxDwellValue', 1,
                             'EscalationReleaseLock', 0));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelActivationRule', 16, 'CustomerGroupReview', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'CustomerGroupReview',
                             'Description', 'Matches every transaction with an amount and raises a case keyed on CustomerGroupId, an Inline Script property.',
                             'Priority', 0, 'RuleScriptTypeId', '2', 'BuilderRuleScript', 'Return False',
                             'CoderRuleScript', E'If (Payload.CurrencyAmount > 0) Then\n    Return True\nEnd If\nReturn False',
                             'ResponseElevation', 2, 'EnableResponseElevation', 1, 'ResponseElevationKey', 'AccountId',
                             'ResponseElevationContent', 'Held for review', 'ResponseElevationRedirect', 'https://www.jube.io',
                             'ResponseElevationForeColor', '#000000', 'ResponseElevationBackColor', '#ffe08a',
                             'EnableCaseWorkflow', 1, 'CaseKey', 'CustomerGroupId', 'CaseWorkflowGuid', v_workflow_guid,
                             'CaseWorkflowStatusGuid', v_status_guid, 'ResponsePayload', 1, 'EnableTtlCounter', 0,
                             'SendToActivationWatcher', 0, 'ActivationSample', 1, 'EnableNotification', 0, 'EnableBypass', 0,
                             'Visible', 1, 'EnableReprocessing', 1, 'EnableOverride', 0, 'EnableForce', 0, 'Shadow', 0,
                             'EnableProcess', 0));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelActivationRule', 16, 'VelocityDecline', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'VelocityDecline',
                             'Description', 'Matches an amount of 1000 or more, or more than five transactions in a day. The ActivationRuleEvent example vetoes it for a Staff account.',
                             'Priority', 1, 'RuleScriptTypeId', '2', 'BuilderRuleScript', 'Return False',
                             'CoderRuleScript', E'If (Payload.CurrencyAmount >= 1000 Or Abstraction.VolumeIn24h > 5) Then\n    Return True\nEnd If\nReturn False',
                             'ResponseElevation', 6, 'EnableResponseElevation', 1, 'ResponseElevationKey', 'AccountId',
                             'ResponseElevationContent', 'Declined for velocity', 'ResponseElevationRedirect', 'https://www.jube.io',
                             'ResponseElevationForeColor', '#ffffff', 'ResponseElevationBackColor', '#c62828',
                             'EnableCaseWorkflow', 1, 'CaseKey', 'AccountId', 'CaseWorkflowGuid', v_workflow_guid,
                             'CaseWorkflowStatusGuid', v_status_guid, 'ResponsePayload', 1, 'EnableTtlCounter', 0,
                             'SendToActivationWatcher', 1, 'ActivationSample', 1, 'EnableNotification', 0, 'EnableBypass', 0,
                             'Visible', 1, 'EnableReprocessing', 1, 'EnableOverride', 0, 'EnableForce', 0, 'Shadow', 0,
                             'EnableProcess', 0));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelActivationRule', 16, 'CountLargePayment', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'CountLargePayment',
                             'Description', 'Increments DeclinesByAccount for an amount of 1000 or more. The TtlCounterIncrementEvent example doubles the increment for a card not present payment.',
                             'Priority', 2, 'RuleScriptTypeId', '2', 'BuilderRuleScript', 'Return False',
                             'CoderRuleScript', E'If (Payload.CurrencyAmount >= 1000) Then\n    Return True\nEnd If\nReturn False',
                             'ResponseElevation', 0, 'EnableResponseElevation', 0, 'ResponseElevationKey', '', 'CaseKey', '',
                             'EnableCaseWorkflow', 0, 'ResponsePayload', 0, 'EnableTtlCounter', 1,
                             'EntityAnalysisModelTtlCounterGuid', v_counter_guid,
                             'EntityAnalysisModelGuidTtlCounter', '{ModelGuid}',
                             'SendToActivationWatcher', 0, 'ActivationSample', 1, 'EnableNotification', 0, 'EnableBypass', 0,
                             'Visible', 0, 'EnableReprocessing', 0, 'EnableOverride', 0, 'EnableForce', 0, 'Shadow', 0,
                             'EnableProcess', 0));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelResponseElevationRange', 19, 'Review', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'Review',
                             'Description', 'Holds the payment. The HoldEvent example vetoes the hold for an amount below 5.',
                             'Minimum', 1, 'Maximum', 4, 'Decline', 0, 'Hold', 1, 'Locked', 0, 'Deleted', 0,
                             'Content', 'Held for review', 'Redirect', 'https://www.jube.io', 'ForeColor', '#000000',
                             'BackColor', '#ffe08a', 'EnableHttpEndpoint', 0, 'EnableNotification', 0));

                         PERFORM pg_temp.ise_row('EntityAnalysisModelResponseElevationRange', 19, 'Decline', jsonb_build_object(
                             'EntityAnalysisModelId', v_model, 'Name', 'Decline',
                             'Description', 'Declines the payment, notifies and calls a web hook. The NotificationEvent and WebhookEvent examples reroute the notification and add the region to the address. The destinations are example.com placeholders.',
                             'Minimum', 5, 'Maximum', 10, 'Decline', 1, 'Hold', 0, 'Locked', 0, 'Deleted', 0,
                             'Content', 'Declined', 'Redirect', 'https://www.jube.io', 'ForeColor', '#ffffff',
                             'BackColor', '#c62828', 'EnableHttpEndpoint', 1, 'HttpEndpoint', 'https://example.com/hooks/decline',
                             'HttpEndpointTypeId', 1, 'EnableNotification', 1, 'NotificationTypeId', 1,
                             'NotificationDestination', 'fraud-team@example.com', 'NotificationSubject', 'Payment declined',
                             'NotificationBody', 'A payment was declined by the Inline Script Events demonstration model.'));

                         v_role := pg_temp.seed_role_guid();

                         IF v_role IS NOT NULL THEN
                             PERFORM pg_temp.ise_row('EntityAnalysisModelRole', NULL, 'Administrator',
                                 jsonb_build_object('EntityAnalysisModelGuid', '{ModelGuid}', 'RoleRegistryGuid', v_role));
                             PERFORM pg_temp.ise_row('CaseWorkflowRole', NULL, 'Administrator',
                                 jsonb_build_object('CaseWorkflowGuid', v_workflow_guid, 'RoleRegistryGuid', v_role));
                             PERFORM pg_temp.ise_row('CaseWorkflowStatusRole', NULL, 'Administrator',
                                 jsonb_build_object('CaseWorkflowStatusGuid', v_status_guid, 'RoleRegistryGuid', v_role));
                         END IF;
                     END
                     $seed$;
                     """;
        }
    }
}
