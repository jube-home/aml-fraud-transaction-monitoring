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

namespace Jube.Migrations.Branches.VueVapor
{
    using Announcements;
    using Data.Security;
    using DynamicEnvironment;
    using FluentMigrator;
    using Helpers;
    using Helpers.ExtractionSources;

    [Migration(2026120212000100, TransactionBehavior.None)]
    public class SeedDemonstration(DynamicEnvironment dynamicEnvironment) : AnnouncedMigration
    {
        public override void Up()
        {
            Stage("ensuring the example model.");
            Execute.Sql(SeedScript.ExampleModel());

            Stage("seeding the graph, checklists, key journal and Svirfd demonstrations.");
            SeedScript.Run(this, "CorrectDemoLatitudeAndLongitudeForTheMap");
            SeedScript.Run(this, "SimplifyExampleFormMarkup");
            SeedScript.Run(this, "SeedGraphDemonstration");
            SeedScript.Run(this, "CreateEntityAnalysisModelGraphRecallTables");
            SeedScript.Run(this, "SeedDemonstrationCaseChecklists");
            SeedScript.Run(this, "MoveCaseKeyJournalIndexingToArchiveKey");
            CaseWorkflowXPathSourceData.NameTheSourceOfSeededExtractions(this);
            SeedScript.Run(this, "CreateEntityAnalysisModelSvirfdTables");
            SeedScript.Run(this, "ConvertSeededDisplayInlineStyleToClass");
            SeedScript.Run(this, "AddResponsePayloadToIssueOtpInlineScript");

            Stage("seeding the demonstration tenant and the exhaustive models.");
            SeedScript.Run(this, "SeedDemonstrationTenant");
            SeedScript.Run(this, "SeedDemonstrationExhaustive");
            SeedScript.Run(this, "SeedDemonstrationFraudScoreInputs");

            Stage("provisioning the default security roles into the demonstration tenant.");
            SeedScript.RunProvisioningDefaultRoles(this, "ProvisionDefaultRoles");

            Stage("provisioning the default processes into the demonstration tenant from their templates.");
            SeedScript.RunProvisioningDefaultProcesses(this, "ProvisionDefaultProcesses");

            Stage("seeding the demonstration users.");
            SeedScript.RunWithPasswordHashes(this, "SeedReviewerUser", UnknownPasswordHash);
            SeedScript.RunWithPasswordHashes(this, "SeedSupervisorAndAnalystUsers", UnknownPasswordHash);

            Stage("seeding the executive dashboards.");
            SeedScript.Run(this, "SeedExecutiveDemonstrationConfiguration");
            SeedScript.RunWithoutTimeout(this, "SeedExecutiveDemonstrationTransactions");
            SeedScript.Run(this, "SeedExecutiveDemonstrationCases");
            SeedScript.Run(this, "SeedExecutiveDemonstrationSupporting");

            Stage("provisioning the default dashboards into the demonstration tenant.");
            SeedScript.RunProvisioningDefaultVisualisations(this, "ProvisionDefaultVisualisations");
            SeedScript.Run(this, "AttachCaseWorkflowDashboardToExampleWorkflow");
            SeedScript.Run(this, "SeedExecutiveDemonstrationLocations");
            SeedScript.RunWithoutTimeout(this, "SeedDemonstrationFraudRiskArchive");
            SeedScript.Run(this, "SeedDemonstrationVisualisationParameters");

            Stage("seeding the smoke test configuration.");
            SeedScript.Run(this, "SeedSmokeTestConfiguration");
            SeedScript.Run(this, "SeedSmokeTestCaseGates");
            SeedScript.Run(this, "SeedSmokeTestCaseDetail");
            SeedScript.Run(this, "SeedSmokeTestQueueVolume");

            Stage("seeding the rule language demonstrations.");
            SeedScript.Run(this, "SeedDemonstrationRuleLanguageActivationRules");
            SeedScript.Run(this, "SeedDemonstrationRuleLanguageGatewayRules");
            SeedScript.Run(this, "SeedDemonstrationRuleLanguageAbstractionRules");
            SeedScript.Run(this, "SeedDemonstrationRuleLanguageAbstractionCalculations");
            SeedScript.Run(this, "SeedDemonstrationRuleLanguageInlineFunctions");

            Stage("seeding the Ask Jooby demonstrations.");
            SeedScript.Run(this, "SeedAskJoobyRunMonitorDemonstrationRuns");
            SeedScript.Run(this, "SeedAskJoobyTurnPlanDemonstration");
            SeedScript.Run(this, "SeedAskJoobyDelegationDemonstration");
            SeedScript.Run(this, "SeedAskJoobyRoutingAndContextDemonstration");
            SeedScript.Run(this, "SeedAskJoobyDriftDemonstration");
            SeedScript.Run(this, "SeedAskJoobyRelevanceDemonstration");
            SeedScript.Run(this, "SeedAskJoobyTurnHealthDemonstration");
            SeedScript.Run(this, "SeedAskJoobyConversations");
            SeedScript.Run(this, "SeedAskJoobyConversationsLive");
            SeedScript.Run(this, "SeedCaseNarrativeDemonstration");
            SeedScript.Run(this, "SeedDerivedCaseWorkflowXPath");

            Stage("seeding the demonstrations taken from execution.");
            SeedScript.Run(this, "SeedDemonstrationXmlModel");
            SeedScript.Run(this, "SeedDemonstrationFromExecution");
            SeedScript.Run(this, "SeedDemonstrationCaseNarrativesAndTriage");
            SeedScript.Run(this, "SeedDemonstrationSavedSearchesAndFormValidators");
            SeedScript.Run(this, "SeedDemonstrationNotificationsWatcherAndElevationRanges");
            SeedScript.Run(this, "GrantProcessRolesTheExampleCaseWorkflow");
            InlineScriptEventsSeed.Run(this);
            SeedScript.Run(this, "SeedDemonstrationAgentReplays");

            Stage("seeding the demonstrations of the remaining features.");
            SeedScript.Run(this, "SeedDemonstrationPaymentHold");
            SeedScript.Run(this, "SeedDemonstrationAbstractionPatterns");
            SeedScript.Run(this, "SeedDemonstrationCaseWorkflowSql");
            SeedScript.Run(this, "SeedDemonstrationDocumentedConfiguration");
            SeedScript.Run(this, "SeedDemonstrationUploadedDataset");
            SeedScript.Run(this, "SeedDemonstrationCaseOutcomes");
            SeedScript.Run(this, "SeedDemonstrationModelOversight");
            SeedScript.Run(this, "SeedDemonstrationReprocessingRecords");
            SeedScript.Run(this, "SeedDemonstrationCaseEvidence");
            SeedScript.Run(this, "SeedDemonstrationHeldPaymentWork");
            SeedScript.Run(this, "SeedDemonstrationRespOrchestratorHistory");
            SeedScript.Run(this, "SeedDemonstrationFirstResponderThresholds");
            SeedScript.Run(this, "SeedDemonstrationAskJoobyBenchmark");
            SeedScript.Run(this, "GrantTheSeededReviewerTheExampleCaseWorkflow");
            SeedScript.Run(this, "SeedDemonstrationWhatTheModelDidAndRuleScores");
            SeedScript.Run(this, "SeedDemonstrationRespMessageQueueDeadLetters");
            SeedScript.Run(this, "SeedDemonstrationRespMessageQueuePerformanceCounters");

            Stage("completing existing rows.");
            CaseData.SwitchOffLegalHoldWhereUnset(this);
            AskJoobyData.MarkConversationsWithoutAnOriginAsStartedInAskJooby(this);
            SanctionData.GiveImportsWithoutOneAnIdentityAndStatus(this);
            SanctionData.RekeyEntryHashesToSha256(this);
        }

        public override void Down()
        {
        }

        private string UnknownPasswordHash()
        {
            return HashPassword.Argon2(HashPassword.CreateSecurePassword(48),
                dynamicEnvironment.AppSettings("PasswordHashingKey"));
        }
    }
}