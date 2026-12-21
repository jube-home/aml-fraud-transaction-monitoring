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
    using DynamicEnvironment;
    using FluentMigrator;
    using Helpers;
    using Helpers.ExtractionSources;
    using Helpers.TokenNames;

    [Migration(2026120212000000)]
    public class DatabaseMigration(DynamicEnvironment dynamicEnvironment) : AnnouncedMigration
    {
        public override void Up()
        {
            RenameTables();
            CreateTables();
            AlterTables();
            AddIndexes();
            AddForeignKeys();
            AddPermissions();
            CarryExistingData();
            StoreNamesAsTokens();
        }

        public override void Down()
        {
        }

        private void RenameTables()
        {
            Stage("renaming the analytics, cache and comparison tables.");

            RenameSchema.RenameAdvancedAnalyticsStateToAskJoobyAnalytics(this);
            RenameSchema.RenameRedisObjectsToResp(this);
            RenameSchema.ReplaceExportPeekWithPreservationDiff(this);
        }

        private void CreateTables()
        {
            Stage("creating tables.");

            ProcessSchema.CreateEngineSchema(this);
            ModelSchema.CreateTables(this);
            AskJoobySchema.CreateTables(this);
            ObservabilitySchema.CreateTables(this);
            CaseSchema.CreateTables(this);
            CaseAgentSchema.CreateTables(this);
            CaseChecklistSchema.CreateTables(this);
            ProcessSchema.CreateTables(this);
            CaseNoteSchema.CreateTables(this);
            CaseKeyJournalSchema.CreateTables(this);
            CaseReportSchema.CreateTables(this);
            CaseSuppressionSchema.CreateTables(this);
            GraphSchema.CreateTables(this);
            CaseWorkflowSchema.CreateTables(this);
            PaymentHoldSchema.CreateTables(this);
            SvirfdSchema.CreateTables(this);
            PlatformSchema.CreateTables(this);
            ExhaustiveSchema.CreateTables(this);
            PreservationSchema.CreateTables(this);
            SanctionSchema.CreateTables(this);
            SeedGuardingSchema.CreateTables(this);
            DefaultRoleTemplateSchema.CreateTables(this);
            DefaultWorkingCalendarTemplateSchema.CreateTables(this);
            DefaultProcessTemplateSchema.CreateTables(this);
            DefaultTemplateSchema.CreateTables(this);
        }

        private void AlterTables()
        {
            Stage("altering existing tables.");

            ModelSchema.AlterTables(this);
            AskJoobySchema.AlterTables(this);
            ArchiveSchema.AlterTables(this);
            ObservabilitySchema.AlterTables(this);
            CacheSchema.AlterTables(this);
            CaseSchema.AlterTables(this);
            CaseNoteSchema.AlterTables(this);
            CaseWorkflowSchema.AlterTables(this);
            ExhaustiveSchema.AlterTables(this);
            SecuritySchema.AlterTables(this);
            SanctionSchema.AlterTables(this);
            VisualisationSchema.AlterTables(this);
            DefaultWorkingCalendarTemplateSchema.AlterTables(this);
        }

        private void AddIndexes()
        {
            Stage("adding indexes to existing tables.");

            AskJoobySchema.AddIndexesToExistingTables(this);
            ObservabilitySchema.AddIndexesToExistingTables(this);
            CacheSchema.AddIndexesToExistingTables(this);
            ArchiveSchema.AddEntryGuidIndexWhereArchiveKeyIsSmall(this);
            ModelSchema.MakeEntityApprovalUniqueAmongLiveRows(this);
        }

        private void AddForeignKeys()
        {
            Stage("adding foreign keys.");

            ModelSchema.AddForeignKeys(this);
            AskJoobySchema.AddForeignKeys(this);
            CaseSchema.AddForeignKeys(this);
            ProcessSchema.AddForeignKeys(this);
            CaseNoteSchema.AddForeignKeys(this);
            CaseKeyJournalSchema.AddForeignKeys(this);
            CaseReportSchema.AddForeignKeys(this);
            CaseSuppressionSchema.AddForeignKeys(this);
            GraphSchema.AddForeignKeys(this);
            PaymentHoldSchema.AddForeignKeys(this);
            SvirfdSchema.AddForeignKeys(this);
            PlatformSchema.AddForeignKeys(this);
            ExhaustiveSchema.AddForeignKeys(this);
            PreservationSchema.AddForeignKeys(this);
            SanctionSchema.AddForeignKeys(this);
            DefaultTemplateSchema.AddForeignKeys(this);
            DefaultRoleTemplateSchema.AddForeignKeys(this);
            DefaultWorkingCalendarTemplateSchema.AddForeignKeys(this);
        }

        private void AddPermissions()
        {
            Stage("adding permissions.");

            PermissionData.AddPermissions(this);
            PermissionData.GrantChecklistOverrideToCaseSupervisors(this);
            PermissionData.SplitReprocessingPermission(this);
            PermissionData.GrantCaseSupervisionToAdministrators(this);
            PermissionData.NameTelemetryPermissionsAsDeleted(this);
            DefaultRoleTemplateData.Fill(this);
            DefaultWorkingCalendarTemplateData.Fill(this);
            DefaultProcessTemplateData.Fill(this);
        }

        private void CarryExistingData()
        {
            Stage("carrying existing data onto the new columns and tables.");

            SecurityData.TightenTheStockContentSecurityPolicy(this);
            SecurityData.ExemptTheArchiveJsonOfACaseFromTheTemplateDelimiterSignature(this);
            VisualisationData.OrderSeriesAndSetDisplayKinds(this);
            VisualisationData.SetContextKindOfExistingVisualisations(this);
            CaseData.WriteStatusTransitionsOfExistingCases(this);
            CaseData.PutExistingFilesUnderANote(this);
            CaseData.MarkVersionOneFormsAndDisplays(this);
            CaseNoteSchema.AddCaseFileParentCheck(this);
            ResponseElevationRangeData.CarryResponseElevationsOntoRanges(this);
            ResponseElevationRangeData.CarryRuleNotificationsOntoRanges(this);
            ModelData.ApproveExistingOverrides(this);
            ModelData.RecordTheRequirementOnExistingApprovals(this, dynamicEnvironment);
            ModelData.EnablePayloadAndSetItsLocation(this);
            ModelData.SwitchOffShadowAndProcessWhereUnset(this);
            ModelData.CorrectTheGmailDictionaryExpression(this);
            SanctionData.PointTheUnitedKingdomListAtItsNewAddress(this);
            SanctionData.CorrectTheUnitedKingdomAndAlternateNamesMappings(this);
            SanctionData.AddUsRestrictedPartiesSource(this);
            AskJoobyData.AddEmbeddingFee(this);
            AskJoobyData.AddTheDefaultRerankerFee(this);
            AskJoobyData.NameTheDefaultRerankerOnTheModelTypeColumns(this);
            VisualisationData.DescribeTheVisualisationGrantAsCoveringItsTilesAndParameters(this);
            AskJoobyData.CopyErrataOntoPromptAdditions(this);
            PlatformData.AddThePlatformHoldSwitch(this);
            PlatformData.GiveEveryTenantAWorkingCalendar(this);
            PlatformData.WorkOutBusyWorkerThreads(this);
            CaseWorkflowXPathSourceData.NameTheSourceOfExistingExtractions(this);
            DefaultTemplateData.Fill(this);
        }

        private void StoreNamesAsTokens()
        {
            Stage(
                "storing the names of fields and rules as the tokens rule code uses, and the seeded gateway rule as a token.");

            StoredTokenNameData.EscapeStoredNames(this);
        }
    }
}