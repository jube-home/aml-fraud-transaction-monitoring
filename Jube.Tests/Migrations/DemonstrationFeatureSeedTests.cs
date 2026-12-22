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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Seeding;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Service.Charts.Datasource.Template;
using Jube.Service.Charts.Datasource.Template.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DemonstrationFeatureSeedTests(DatabaseFixture fx)
    {
        private const string Fingerprint = """
                                           select concat_ws(',',
                                               (select count(*) from "EntityAnalysisModelAbstractionRule"),
                                               (select count(*) from "EntityAnalysisModelActivationRule"),
                                               (select count(*) from "EntityApproval"),
                                               (select count(*) from "CaseWorkflowStatus"),
                                               (select count(*) from "CaseWorkflowStatusRole"),
                                               (select count(*) from "CaseWorkflowDisplay"),
                                               (select count(*) from "CaseWorkflowForm"),
                                               (select count(*) from "CaseWorkflowFormValidator"),
                                               (select count(*) from "CaseWorkflowAction"),
                                               (select count(*) from "CaseWorkflowMacro"),
                                               (select count(*) from "CaseStatusTransition"),
                                               (select count(*) from "CaseEvent"),
                                               (select count(*) from "EntityRiskRating"),
                                               (select count(*) from "ModelGovernanceRecord"),
                                               (select count(*) from "ModelDriftObservation"),
                                               (select count(*) from "EntityAnalysisModelReprocessingRule"),
                                               (select count(*) from "EntityAnalysisModelReprocessingRuleInstance"),
                                               (select count(*) from "CaseNote"),
                                               (select count(*) from "CaseFile"),
                                               (select count(*) from "Archive"),
                                               (select count(*) from "EntityAnalysisModelHoldDecision"),
                                               (select count(*) from "RespOrchestratorQuorum"),
                                               (select count(*) from "RespOrchestratorStatus"),
                                               (select count(*) from "RespOrchestratorEvent"),
                                               (select count(*) from "FirstResponderThreshold"),
                                               (select count(*) from "FirstResponderThresholdVersion"),
                                               (select count(*) from "AskJoobyModelProfile"),
                                               (select count(*) from "AskJoobyBenchmarkInstance"),
                                               (select count(*) from "AskJoobyBenchmarkProbeResult"),
                                               (select count(*) from "AskJoobyBenchmarkAskResult"),
                                               (select count(*) from "AskJoobyBenchmarkLoadResult"),
                                               (select count(*) from "VisualisationRegistry"),
                                               (select count(*) from "VisualisationRegistryParameter"),
                                               (select count(*) from "VisualisationRegistryDatasource"),
                                               (select count(*) from "CaseWorkflowFormRole"),
                                               (select count(*) from "VisualisationRegistryDatasourceSeries"),
                                               (select count(*) from "ExhaustiveInstanceCsv"),
                                               (select count(*) from "ExhaustiveInstanceCsvRow"),
                                               (select count(*) from "ExhaustiveInstanceDatasetUpload"))
                                           """;

        public static TheoryData<string> Seeds => new()
        {
            "SeedDemonstrationAbstractionPatterns",
            "SeedDemonstrationCaseWorkflowSql",
            "SeedDemonstrationCaseOutcomes",
            "SeedDemonstrationModelOversight",
            "SeedDemonstrationReprocessingRecords",
            "SeedDemonstrationCaseEvidence",
            "SeedDemonstrationHeldPaymentWork",
            "SeedDemonstrationRespOrchestratorHistory",
            "SeedDemonstrationFirstResponderThresholds",
            "SeedDemonstrationAskJoobyBenchmark",
            "SeedDemonstrationWhatTheModelDidAndRuleScores",
            "SeedDemonstrationVisualisationParameters",
            "SeedDemonstrationDocumentedConfiguration",
            "SeedDemonstrationUploadedDataset"
        };

        private static string Script(string seed)
        {
            return SeedScript.Compose(SeedScript.Read(seed));
        }

        private static async Task<string> TextAsync(NpgsqlConnection connection, string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection);

            return Convert.ToString(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static async Task RunAsync(NpgsqlConnection connection, string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.CommandTimeout = 600;

            await command.ExecuteNonQueryAsync();
        }

        private async Task InRolledBackTransactionAsync(Func<NpgsqlConnection, Task> act)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var transaction = await connection.BeginTransactionAsync();

            await act(connection);

            await transaction.RollbackAsync();
        }

        [Theory]
        [MemberData(nameof(Seeds))]
        public Task TheSeedIsAppliedAndSeedingAgainAddsNothingAsync(string seed)
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, $"""
                                              select "TargetId" from "SeedProvenance"
                                              where "SeedKey" = '{SeedAnchors.Key(seed)}' and "TableName" = 'SeedUnit' and "Deleted" = 0
                                              """)).Should().BeOneOf("1", "2");

                var before = await TextAsync(connection, Fingerprint);

                await RunAsync(connection, Script(seed));

                (await TextAsync(connection, Fingerprint)).Should().Be(before);
            });
        }

        [Fact]
        public Task EveryFeatureHasItsIllustrativeRowsAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select concat_ws(',',
                                                 (select count(*) > 0 from "EntityAnalysisModelAbstractionRule" where "Name" = 'CountOver30EUR1Day' and "CoderRuleScript" like '%> 30)%'),
                                                 (select count(*) > 0 from "ExhaustiveSearchInstanceVariable" where "Name" = 'Abstraction.CountOver30EUR1Day'),
                                                 (select count(*) >= 11 from "EntityAnalysisModelAbstractionRule" where "Name" like 'Pattern%'),
                                                 (select count(distinct s."OutcomeId") from "Case" c join "CaseWorkflowStatus" s on s."Guid" = c."CaseWorkflowStatusGuid"
                                                  where s."Name" in ('Fraudulent', 'Not Fraudulent') and c."ClosedStatusId" = 3),
                                                 (select count(*) from "CaseWorkflowFormValidator" v join "CaseWorkflowForm" f on f."Guid" = v."CaseWorkflowFormGuid"
                                                  where f."Name" = 'Customer contact'),
                                                 (select count(distinct "SourceId") from "ModelDriftObservation"),
                                                 (select count(distinct "ContentType") from "CaseFile"),
                                                 (select count(*) > 0 from "CaseFile" where "Hash" = encode(sha256("Object"), 'hex')),
                                                 (select count(*) from "EntityAnalysisModelHoldDecision" where "CreatedUser" = 'Reviewer'),
                                                 (select count(*) from "EntityAnalysisModelReleaseHook" where "Name" = 'Demonstration release (mock bank)'
                                                  and "EnableNotification" = 0 and "ReleaseNotificationSubject" is not null))
                                             """)).Should().Be("t,t,t,2,4,4,3,t,1,1");
            });
        }

        [Fact]
        public Task TheDocumentedFormTilesAndUploadedDatasetAreSeededAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select concat_ws(',',
                                                 (select count(*) from "CaseWorkflowForm" f join "CaseWorkflow" w on w."Id" = f."CaseWorkflowId"
                                                  where w."Name" = 'Detailed Account Financial Transactions Cases' and f."Name" = 'SAR' and coalesce(f."Deleted", 0) = 0),
                                                 (select count(*) > 0 from "CaseWorkflowFormRole" r join "CaseWorkflowForm" f on f."Guid" = r."CaseWorkflowFormGuid"
                                                  where f."Name" = 'SAR' and coalesce(f."Deleted", 0) = 0),
                                                 (select count(*) from "CaseWorkflowForm" f
                                                  cross join lateral regexp_matches(f."Html", '(input[^>]*|textarea) name="[A-Za-z]+"', 'g')
                                                  where f."Name" = 'SAR' and coalesce(f."Deleted", 0) = 0))
                                             """)).Should().Be("1,t,6");

                (await TextAsync(connection, """
                                             select string_agg(concat_ws('|', d."Name", d."DisplayKindId", d."TemplateText" is not null,
                                                 (select count(*) from "VisualisationRegistryDatasourceSeries" s where s."VisualisationRegistryDatasourceId" = d."Id")), ';' order by d."Name")
                                             from "VisualisationRegistryDatasource" d join "VisualisationRegistry" v on v."Id" = d."VisualisationRegistryId"
                                             where v."Name" = 'ExampleVisualisation' and d."Name" in ('ExampleList', 'ExampleMap') and coalesce(d."Deleted", 0) = 0
                                             """)).Should().Be("ExampleList|29|t|2;ExampleMap|28|f|4");

                (await TextAsync(connection, """
                                             select concat_ws(',', d."StatusId", d."RowCount",
                                                 (select count(*) from "ExhaustiveInstanceCsvRow" r where r."ExhaustiveInstanceCsvId" = d."Id"),
                                                 (select count(distinct r."EntityAnalysisModelInstanceEntryGuid") from "ExhaustiveInstanceCsvRow" r where r."ExhaustiveInstanceCsvId" = d."Id"),
                                                 (select count(*) from "ExhaustiveInstanceDatasetUpload" u where u."DatasetId" = d."Id" and u."StatusId" = 3))
                                             from "ExhaustiveInstanceCsv" d where d."Name" = 'Demonstration'
                                             """)).Should().Be("1,240,240,240,1");
            });
        }

        [Fact]
        public Task TheParametersDemonstrationHasAUsedAnUnusedAndAnUndeclaredParameterAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select concat_ws(',',
                                                 (select count(*) from "VisualisationRegistry" v
                                                  join "VisualisationRegistryRole" g on g."VisualisationRegistryGuid" = v."Guid" and g."Deleted" = 0
                                                  where v."Name" = 'Parameters Demonstration' and v."Active" = 1),
                                                 (select string_agg(p."Name", '|' order by p."Name") from "VisualisationRegistryParameter" p
                                                  join "VisualisationRegistry" v on v."Id" = p."VisualisationRegistryId"
                                                  where v."Name" = 'Parameters Demonstration'),
                                                 (select count(*) from "VisualisationRegistryDatasource" d
                                                  join "VisualisationRegistry" v on v."Id" = d."VisualisationRegistryId"
                                                  where v."Name" = 'Parameters Demonstration'
                                                    and d."Command" like '%@Frequency_Greater_Than%'
                                                    and d."Command" like '%@Percentage_Contribution_Greater_Than%'
                                                    and d."Command" not like '%@Rule_Name_Contains%'))
                                             """)).Should().Be("1,Frequency_Greater_Than|Rule_Name_Contains,1");
            });
        }

        [Fact]
        public Task TheSeededTransactionsCarryTheResponseElevationOutcomeIdTheEngineWouldHaveStampedAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select concat_ws(',',
                                                 (select count(*) > 0 from "Archive" where "EntryKeyValue" like 'WMD-%' and "ResponseElevationOutcomeId" = 1),
                                                 (select count(*) > 0 from "Archive" where "EntryKeyValue" like 'WMD-%' and "ResponseElevationOutcomeId" = 2),
                                                 (select count(*) from "Archive" where "ResponseElevationOutcomeId" not in (0, 1, 2)),
                                                 (select count(*) from "Archive" where "EntryKeyValue" like 'WMD-%' and "ResponseElevationOutcomeId" <> case "ResponseElevation" when 4 then 1 else 2 end),
                                                 (select count(*) from "Archive" where "EntryKeyValue" like 'WMD-%'
                                                    and "ResponseElevationOutcomeId" <> ("Json" ->> 'responseElevationOutcomeId')::smallint))
                                             """)).Should().Be("t,t,0,0,0");
            });
        }

        [Fact]
        public Task TheSeededTransactionsCarryScoresTheirThresholdBreachAndEveryTagOfTheModelAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select concat_ws(',',
                                                 (select count(*) > 1000 from "Archive" where "EntryKeyValue" like 'EXE-%' and "Json" -> 'exhaustiveAdaptation' ? 'FraudScore'),
                                                 (select count(*) > 0 from "Archive" where "EntryKeyValue" like 'EXE-%' and not ("Json" ? 'exhaustiveAdaptation')),
                                                 (select count(*) from "Archive" where "Json" ? 'thresholdBreach'
                                                    and ("Json" -> 'thresholdBreach' ->> 'FraudScore')::boolean
                                                        <> (("Json" -> 'exhaustiveAdaptation' ->> 'FraudScore')::double precision >= 0.8)),
                                                 (select count(*) from "Archive" where "Json" ? 'thresholdBreach'
                                                    and ("Json" -> 'thresholdBreach' ->> 'ExampleFraudScoreLocalEndpoint')::boolean
                                                        <> (("Json" -> 'httpAdaptation' -> 'ExampleFraudScoreLocalEndpoint' ->> 'value')::double precision >= 0.5)),
                                                 (select count(*) > 0 from "Archive" where ("Json" -> 'thresholdBreach' ->> 'FraudScore')::boolean),
                                                 (select count(distinct t."Name") from "ArchiveTag" t
                                                  where t."Name" in ('ConfirmedFraud', 'FalsePositive', 'CustomerVerified', 'MoneyMule')),
                                                 (select "MonitoringThreshold" from "ExhaustiveSearchInstance"
                                                  where "Guid" = 'ac6d8875-b5fe-4e6e-8576-d4257cdc993d' limit 1),
                                                 (select count(*) from "EntityAnalysisModelHttpAdaptation" where "MonitoringThreshold" is not null))
                                             """)).Should().Be("t,t,0,0,t,4,0.8,0");
            });
        }

        [Fact]
        public Task TheFirstResponderThresholdsRaiseOneCheckAndSwitchAnotherOffEachWithItsReasonAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select string_agg(concat_ws('|', t."Key", coalesce(t."OverrideValue"::text, '-'), t."Active",
                                                 v."ActionId", v."ChangeNote" is not null, t."CreatedUser"), ';' order by t."Key")
                                             from "FirstResponderThreshold" t
                                             join "FirstResponderThresholdVersion" v on v."FirstResponderThresholdId" = t."Id" and v."Version" = 1
                                             where t."Deleted" = 0 and t."Key" in ('Runtime.CpuShare', 'AskJooby.OffTrackTurns')
                                             """)).Should()
                    .Be("AskJooby.OffTrackTurns|-|0|1|t|Administrator;Runtime.CpuShare|90|1|1|t|Administrator");
            });
        }

        [Fact]
        public Task TheModelBenchmarkDemonstrationHasThreeProfilesOneBaselineAndAFailedBlockingProbeAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select concat_ws(',',
                                                 (select count(*) from "AskJoobyModelProfile" where "Deleted" = 0),
                                                 (select count(*) from "AskJoobyModelProfile" where "Deleted" = 0 and "Baseline" = 1),
                                                 (select count(*) from "AskJoobyModelProfile" where "ProtectedApiKey" is not null),
                                                 (select count(*) from "AskJoobyBenchmarkInstance" where "KindId" = 1),
                                                 (select count(*) from "AskJoobyBenchmarkInstance" where "KindId" = 2),
                                                 (select count(*) from "AskJoobyBenchmarkProbeResult" r join "AskJoobyBenchmarkInstance" i on i."Id" = r."AskJoobyBenchmarkInstanceId"
                                                     join "AskJoobyModelProfile" p on p."Id" = i."AskJoobyModelProfileId"
                                                     where p."Name" = 'Illustrative 8 GB local' and r."Blocking" = 1 and r."OutcomeId" = 3),
                                                 (select count(*) from "AskJoobyBenchmarkAskResult" where "ErrorKindId" = 1),
                                                 (select count(*) from "AskJoobyBenchmarkInstance" i where i."KindId" = 2
                                                     and i."AsksDone" <> (select count(*) from "AskJoobyBenchmarkAskResult" r where r."AskJoobyBenchmarkInstanceId" = i."Id")),
                                                 (select count(*) from "AskJoobyBenchmarkInstance" where "KindId" = 3),
                                                 (select count(*) from "AskJoobyBenchmarkLoadResult"))
                                             """)).Should().Be("3,1,0,3,2,2,4,0,1,4");
            });
        }

        [Fact]
        public Task TheRespOrchestratorHistoryTellsAFailoverAnEtcdOutageAndADegradedQuorumAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select concat_ws(',',
                                                 (select count(distinct "Instance") from "RespOrchestratorQuorum" where "ClusterName" = 'demonstration'),
                                                 (select count(distinct "NodeEndpoint") from "RespOrchestratorStatus" where "ClusterName" = 'demonstration'),
                                                 (select "EstimatedLossBytes" from "RespOrchestratorEvent" where "ClusterName" = 'demonstration' and "EventTypeId" = 7),
                                                 (select count(*) > 0 from "RespOrchestratorEvent" where "ClusterName" = 'demonstration' and "EventTypeId" = 13),
                                                 (select count(*) from "RespOrchestratorEvent" where "ClusterName" = 'demonstration' and "PartyId" = 1 and "EventTypeId" in (19, 20)),
                                                 (select count(*) > 0 from "RespOrchestratorQuorum" where "ClusterName" = 'demonstration' and "ObserverQuorumBasisId" = 2),
                                                 (select count(*) > 0 from "RespOrchestratorStatus" where "ClusterName" = 'demonstration' and "LagBytes" > 1048576))
                                             """)).Should().Be("3,4,4096,t,2,t,t");
            });
        }

        private const string SeededMakers = """
                                            select concat_ws(',',
                                                (select count(*) from "CaseSuppression" s join "Case" c on c."Id" = s."CaseId"
                                                 where c."CaseKeyValue" = 'SMK-SU-PENDING-01' and s."CreatedUser" = 'Supervisor' and s."UpdatedUser" = 'Supervisor'),
                                                (select count(*) from "CaseSuppression" s join "Case" c on c."Id" = s."CaseId"
                                                 where c."CaseKeyValue" = 'SMK-SU-FORCE-TARGET-01' and s."CreatedUser" = 'Supervisor'),
                                                (select count(*) from "CaseSuppression" s join "Case" c on c."Id" = s."CaseId"
                                                 where c."CaseKeyValue" = 'SMK-SU-OWN-REQUEST-01' and s."CreatedUser" = 'Administrator'),
                                                (select count(*) from "CaseSuppression" s join "Case" c on c."Id" = s."CaseId"
                                                 where c."CaseKeyValue" in ('SMK-SU-PENDING-LAPSED-01', 'SMK-SU-PENDING-EXPIRED-01') and s."CreatedUser" = 'Amara Okafor'))
                                            """;

        private const string PendingDemonstrationRequests = """
                                                            select s."Id", s."CreatedUser",
                                                                   exists (select 1 from "UserRegistry" u where u."Name" = s."CreatedUser" and u."Active" = 1 and coalesce(u."Deleted", 0) = 0) as maker_is_a_user,
                                                                   (select count(*) from "CaseSuppressionTarget" t
                                                                    join "EntityAnalysisModelActivationRule" r on r."Name" = t."RuleName" and r."EntityAnalysisModelId" = (select m."Id" from "EntityAnalysisModel" m where m."Guid" = t."EntityAnalysisModelGuid" and coalesce(m."Deleted", 0) = 0 limit 1)
                                                                    where t."CaseSuppressionId" = s."Id" and r."EnableOverride" = 1 and coalesce(r."Deleted", 0) = 0) as override_targets
                                                            from "CaseSuppression" s join "Case" c on c."Id" = s."CaseId"
                                                            where s."StateId" = 1 and s."Version" = 1 and c."CaseKeyValue" ~ '^ACC-S[0-9]{4}$'
                                                            order by s."Id"
                                                            """;

        [Fact]
        public Task TheSeededPendingOverrideRequestsCanBeApprovedExceptTheOneWhoseMakerIsGoneAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, SeededMakers)).Should().Be("1,1,1,2");

                (await TextAsync(connection, """
                                             select count(distinct r."Name") from "CaseSuppressionTarget" t
                                             join "CaseSuppression" s on s."Id" = t."CaseSuppressionId" join "Case" c on c."Id" = s."CaseId"
                                             join "EntityAnalysisModelActivationRule" r on r."Name" = t."RuleName"
                                             where c."CaseKeyValue" = 'SMK-SU-PENDING-01' and t."OverrideKindId" = 0 and r."EnableOverride" = 1 and coalesce(r."Deleted", 0) = 0
                                             """)).Should().Be("1");

                await using var command = new NpgsqlCommand(PendingDemonstrationRequests, connection);
                await using var reader = await command.ExecuteReaderAsync();
                var approvable = 0;
                var gone = 0;

                while (await reader.ReadAsync())
                {
                    if (reader.GetBoolean(2) && reader.GetInt64(3) > 0)
                    {
                        approvable++;
                    }
                    else
                    {
                        gone++;
                    }
                }

                gone.Should().Be(1);
                approvable.Should().BeGreaterThanOrEqualTo(2);
            });
        }

        [Fact]
        public Task NoSeededDashboardStillDecidesAnOutcomeFromTheCloseReasonAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                (await TextAsync(connection, """
                                             select count(*) from "VisualisationRegistryDatasource"
                                             where "Command" ~ 'ClosedReasonId" IN \([0-9, ]+\) OR st\."OutcomeId"'
                                             """)).Should().Be("0");
            });
        }

        [Fact]
        public Task AValueFieldAPersonChoseIsKeptAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                await RunAsync(connection, """
                                           update "CaseWorkflow" set "ValueField" = 'CurrencyAmount'
                                           where "Name" = 'Detailed Account Financial Transactions Cases'
                                           """);

                await RunAsync(connection, Script("SeedDemonstrationCaseWorkflowSql"));

                (await TextAsync(connection, """
                                             select "ValueField" from "CaseWorkflow" where "Name" = 'Detailed Account Financial Transactions Cases'
                                             """)).Should().Be("CurrencyAmount");
            });
        }

        [Fact]
        public Task AReprocessingRunAPersonStartedIsNotGivenARecordAsync()
        {
            return InRolledBackTransactionAsync(async connection =>
            {
                await RunAsync(connection, """
                                           insert into "EntityAnalysisModelReprocessingRuleInstance" ("EntityAnalysisModelReprocessingRuleId", "StatusId", "CreatedDate", "CreatedUser", "Deleted", "Version")
                                           select "Id", 4, now() at time zone 'utc', 'ZzTest', 0, 1 from "EntityAnalysisModelReprocessingRule"
                                           where "Name" = 'ReprocessHighValueWithCurrentRules'
                                           """);

                await RunAsync(connection, Script("SeedDemonstrationReprocessingRecords"));

                (await TextAsync(connection, """
                                             select count(*) from "EntityAnalysisModelReprocessingRuleInstance" where "CreatedUser" = 'ZzTest' and "RuleScript" is null
                                             """)).Should().Be("1");
            });
        }

        [Fact]
        public async Task TheSqlOfTheSeededCaseRecordsRunsAndTheirTemplatesCompileAsync()
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            var caseId = await TextAsync(connection,
                "select min(\"Id\") from \"Case\" where \"CaseKeyValue\" = 'ACC-441'");

            await using var command = new NpgsqlCommand("""
                                                        select s."Sql", s."Html" from (
                                                            select "Sql", "Html" from "CaseWorkflowDisplay" where "Name" = 'Account history'
                                                            union all select "Sql", "Html" from "CaseWorkflowForm" where "Name" = 'Customer contact'
                                                            union all select "Sql", "NotificationBody" from "CaseWorkflowStatus" where "Name" = 'Not Fraudulent'
                                                            union all select "Sql", "NotificationBody" from "CaseWorkflowAction" where "Name" = 'Escalate with account summary'
                                                            union all select "Sql", "NotificationBody" from "CaseWorkflowMacro" where "Name" = 'Tell the relationship manager') s
                                                        """, connection);

            var records = new List<(string Sql, string Template)>();

            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    records.Add((reader.GetString(0), reader.GetString(1)));
                }
            }

            records.Should().HaveCount(5);

            foreach (var (sql, template) in records)
            {
                var statement = sql.Replace("@CaseKeyValue", "'ACC-441'", StringComparison.Ordinal)
                    .Replace("@Id", caseId, StringComparison.Ordinal);

                (await TextAsync(connection, $"select count(*) from ({statement}) as rows")).Should().NotBe("0");

                var validate = () => DatasourceTemplate.Validate(template);

                if (template.StartsWith("<form", StringComparison.Ordinal))
                {
                    var compile = () => DatasourceTemplate.CompileForm(template, TemplateDialect.FormSql);

                    compile.Should().NotThrow();
                }
                else
                {
                    validate.Should().NotThrow();
                }
            }
        }
    }
}