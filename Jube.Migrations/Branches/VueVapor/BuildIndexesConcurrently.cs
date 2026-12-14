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
    using System.Linq;
    using Announcements;
    using FluentMigrator;
    using Helpers;

    [Migration(2026120212000300, TransactionBehavior.None)]
    public class BuildIndexesConcurrently : AnnouncedMigration
    {
        private const string ArchiveKeyForeignKeyIndexComment =
            "Plain, narrow index on the Archive foreign key. The covering ArchiveKey indexes are partial on Deleted = 0, so they cannot answer the foreign key check made when an Archive row is physically deleted, nor the purge and erasure deletes, which carry no Deleted predicate.";

        private const string ArchiveHoldIndexComment =
            "Holds only: serves the held payments list of a model, oldest transaction first, without reading the transactions that were never held.";

        public static readonly string[] Statements =
        [
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ApplicationLogEntry_CreatedDate" ON "ApplicationLogEntry" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_EntryGuid_Fk" ON "ArchiveKey" ("EntityAnalysisModelInstanceEntryGuid")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKeyVersion_ArchiveKeyId" ON "ArchiveKeyVersion" ("ArchiveKeyId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Archive_Model_ReferenceDate_Hold" ON "Archive" ("EntityAnalysisModelId", "ReferenceDate", "Id") WHERE "Json" ? 'hold'""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveTagVersion_ArchiveTagId" ON "ArchiveTagVersion" ("ArchiveTagId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveVersion_EntityAnalysisModelId" ON "ArchiveVersion" ("EntityAnalysisModelId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiverWarning_CreatedDate" ON "ArchiverWarning" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyAgentGuardRejection_CreatedDate" ON "AskJoobyAgentGuardRejection" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyConversation_Owner_Activity" ON "AskJoobyConversation" ("TenantRegistryId", (lower("CreatedUser")), (COALESCE("UpdatedDate", "CreatedDate", 'epoch'::timestamp)) DESC, "Id" DESC) WHERE ("Deleted" = 0 OR "Deleted" IS NULL) AND ("OriginId" IS NULL OR "OriginId" = 1)""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyConversation_Tenant_Id" ON "AskJoobyConversation" ("TenantRegistryId", "Id" DESC)""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyMessage_CreatedDate" ON "AskJoobyMessage" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyRouting_CreatedDate" ON "AskJoobyRouting" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyRun_CreatedDate" ON "AskJoobyRun" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CachePayloadLatestRemovalBatch_CreatedDate" ON "CachePayloadLatestRemovalBatch" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CachePayloadRemovalBatch_CreatedDate" ON "CachePayloadRemovalBatch" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CacheTtlCounterEntryRemovalBatch_CreatedDate" ON "CacheTtlCounterEntryRemovalBatch" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseCreationWarning_CreatedDate" ON "CaseCreationWarning" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_ClosedDate_Closed" ON "Case" ("ClosedDate") WHERE "ClosedStatusId" = 3""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_EntityAnalysisModelInstanceEntryGuid" ON "Case" ("EntityAnalysisModelInstanceEntryGuid")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Key_Value_Workflow_Closed" ON "Case" ("CaseKey", "CaseKeyValue", "CaseWorkflowGuid", "ClosedStatusId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_LegalHold" ON "Case" ("Id") WHERE "LegalHold" = 1""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Workflow_ClosedDate" ON "Case" ("CaseWorkflowGuid", "ClosedDate") WHERE "ClosedDate" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Workflow_Created" ON "Case" ("CaseWorkflowGuid", "CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Workflow_Deadline" ON "Case" ("CaseWorkflowGuid", "RiskNextDeadlineDate") WHERE "ClosedStatusId" IN (0, 1)""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Workflow_Diary_Open" ON "Case" ("CaseWorkflowGuid", "DiaryDate") WHERE "ClosedStatusId" IN (0, 1) AND "Diary" = 1""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Workflow_LockedUser_Open" ON "Case" ("CaseWorkflowGuid", "LockedUser") WHERE "ClosedStatusId" IN (0, 1) AND "Locked" = 1""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Workflow_Open" ON "Case" ("CaseWorkflowGuid", "CreatedDate") WHERE "ClosedStatusId" IN (0, 1)""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_Workflow_Triage" ON "Case" ("CaseWorkflowGuid", "RiskLaneId", "RiskPriority" DESC NULLS LAST, "CreatedDate", "Id") WHERE "ClosedStatusId" IN (0, 1)""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseEvent_CaseId_Id" ON "CaseEvent" ("CaseId", "Id")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseEvent_CreatedDate" ON "CaseEvent" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseEvent_Type_CreatedDate" ON "CaseEvent" ("CaseEventTypeId", "CreatedDate") INCLUDE ("CaseId", "CreatedUser")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseFile_CaseId" ON "CaseFile" ("CaseId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseNote_AskJoobyConversationId" ON "CaseNote" ("AskJoobyConversationId") WHERE "AskJoobyConversationId" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseNote_CaseId_Id" ON "CaseNote" ("CaseId", "Id")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflow_ImportId" ON "CaseWorkflow" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowAction_ImportId" ON "CaseWorkflowAction" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowActionVersion_CaseWorkflowActionId" ON "CaseWorkflowActionVersion" ("CaseWorkflowActionId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowDisplay_ImportId" ON "CaseWorkflowDisplay" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowDisplayVersion_CaseWorkflowDisplayId" ON "CaseWorkflowDisplayVersion" ("CaseWorkflowDisplayId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowFilter_ImportId" ON "CaseWorkflowFilter" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowFilterVersion_CaseWorkflowFilterId" ON "CaseWorkflowFilterVersion" ("CaseWorkflowFilterId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowForm_ImportId" ON "CaseWorkflowForm" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowFormEntry_CaseId" ON "CaseWorkflowFormEntry" ("CaseId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowFormVersion_CaseWorkflowFormId" ON "CaseWorkflowFormVersion" ("CaseWorkflowFormId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowMacro_ImportId" ON "CaseWorkflowMacro" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowMacroVersion_CaseWorkflowMacroId" ON "CaseWorkflowMacroVersion" ("CaseWorkflowMacroId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowStatus_ImportId" ON "CaseWorkflowStatus" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowStatusVersion_CaseWorkflowStatusId" ON "CaseWorkflowStatusVersion" ("CaseWorkflowStatusId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowVersion_CaseWorkflowId" ON "CaseWorkflowVersion" ("CaseWorkflowId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowXPath_ImportId" ON "CaseWorkflowXPath" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowXPathVersion_CaseWorkflowXPathId" ON "CaseWorkflowXPathVersion" ("CaseWorkflowXPathId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ContainerLogEntry_CreatedDate" ON "ContainerLogEntry" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_DockerContainerMetric_CreatedDate" ON "DockerContainerMetric" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModel_ImportId" ON "EntityAnalysisModel" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelAbstractionCalculation_ImportId" ON "EntityAnalysisModelAbstractionCalculation" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelAbstractionRule_ImportId" ON "EntityAnalysisModelAbstractionRule" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelActivationRule_ImportId" ON "EntityAnalysisModelActivationRule" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelActivationRuleCounterHistory_CreatedDate" ON "EntityAnalysisModelActivationRuleCounterHistory" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelActivationRuleOverride_ImportId" ON "EntityAnalysisModelActivationRuleOverride" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelActivationRuleOverride_Key_Value_Model" ON "EntityAnalysisModelActivationRuleOverride" ("OverrideKey", "OverrideKeyValue", "EntityAnalysisModelGuid", "EntityAnalysisModelActivationRuleName")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelDictionary_ImportId" ON "EntityAnalysisModelDictionary" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelDictionaryKvp_ImportId" ON "EntityAnalysisModelDictionaryKvp" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelEngineSnapshot_CreatedDate" ON "EntityAnalysisModelEngineSnapshot" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelGatewayRule_ImportId" ON "EntityAnalysisModelGatewayRule" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelGatewayRuleCounterHistory_CreatedDate" ON "EntityAnalysisModelGatewayRuleCounterHistory" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelHttpAdaptation_ImportId" ON "EntityAnalysisModelHttpAdaptation" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelInlineFunction_ImportId" ON "EntityAnalysisModelInlineFunction" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelInlineScript_ImportId" ON "EntityAnalysisModelInlineScript" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelList_ImportId" ON "EntityAnalysisModelList" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelListValue_ImportId" ON "EntityAnalysisModelListValue" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelOverride_ImportId" ON "EntityAnalysisModelOverride" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelOverride_Key_Value_Model" ON "EntityAnalysisModelOverride" ("OverrideKey", "OverrideKeyValue", "EntityAnalysisModelGuid")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelRequestXpath_ImportId" ON "EntityAnalysisModelRequestXpath" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelSampleExecutionLog_CreatedDate" ON "EntityAnalysisModelSampleExecutionLog" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelSanction_ImportId" ON "EntityAnalysisModelSanction" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelSynchronisationError_CreatedDate" ON "EntityAnalysisModelSynchronisationError" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelTag_ImportId" ON "EntityAnalysisModelTag" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelTtlCounter_ImportId" ON "EntityAnalysisModelTtlCounter" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EtcdClusterEvent_CreatedDate" ON "EtcdClusterEvent" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EtcdMemberStatus_CreatedDate" ON "EtcdMemberStatus" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstance_ExhaustiveInstanceCsvId" ON "ExhaustiveSearchInstance" ("ExhaustiveInstanceCsvId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstance_ExhaustiveInstanceJsonId" ON "ExhaustiveSearchInstance" ("ExhaustiveInstanceJsonId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstance_ImportId" ON "ExhaustiveSearchInstance" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceData_ExhaustiveSearchInstanceId" ON "ExhaustiveSearchInstanceData" ("ExhaustiveSearchInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceData_ImportId" ON "ExhaustiveSearchInstanceData" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstance_ImportId" ON "ExhaustiveSearchInstancePromotedTrialInstance" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstancePredic_698fa3fe" ON "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstancePredic_a45cb3a8" ON "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ImportId" ON "ExhaustiveSearchInstancePromotedTrialInstanceRoc" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstanceSensit_d9683aa2" ON "ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstanceVariab_980898db" ON "ExhaustiveSearchInstancePromotedTrialInstanceVariable" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstance_ImportId" ON "ExhaustiveSearchInstanceTrialInstance" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceActivationFunc_0ad72a98" ON "ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceSensitivity_ImportId" ON "ExhaustiveSearchInstanceTrialInstanceSensitivity" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceTopologyTrial_ImportId" ON "ExhaustiveSearchInstanceTrialInstanceTopologyTrial" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceVariable_Exhau_6ded074a" ON "ExhaustiveSearchInstanceTrialInstanceVariable" ("ExhaustiveSearchInstanceTrialInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceVariable_ImportId" ON "ExhaustiveSearchInstanceTrialInstanceVariable" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariable_CategoricalFieldId" ON "ExhaustiveSearchInstanceVariable" ("CategoricalFieldId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceId" ON "ExhaustiveSearchInstanceVariable" ("ExhaustiveSearchInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariable_ImportId" ON "ExhaustiveSearchInstanceVariable" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableAnomaly_ImportId" ON "ExhaustiveSearchInstanceVariableAnomaly" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableClassification_ImportId" ON "ExhaustiveSearchInstanceVariableClassification" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogram_ImportId" ON "ExhaustiveSearchInstanceVariableHistogram" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogramAnomaly_ImportId" ON "ExhaustiveSearchInstanceVariableHistogramAnomaly" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogramClass_ImportId" ON "ExhaustiveSearchInstanceVariableHistogramClass" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogramClassifica_e45a4582" ON "ExhaustiveSearchInstanceVariableHistogramClassification" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableMultiCollinearity_ImportId" ON "ExhaustiveSearchInstanceVariableMultiCollinearity" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableMultiCollinearity_T_741a1103" ON "ExhaustiveSearchInstanceVariableMultiCollinearity" ("TestExhaustiveSearchInstanceVariableId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVersion_EntityAnalysisModelId" ON "ExhaustiveSearchInstanceVersion" ("EntityAnalysisModelId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVersion_ExhaustiveSearchInstanceId" ON "ExhaustiveSearchInstanceVersion" ("ExhaustiveSearchInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_HashCacheAssemblyInstanceJournal_CreatedDate" ON "HashCacheAssemblyInstanceJournal" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_LocalCacheInstanceKey_CreatedDate" ON "LocalCacheInstanceKey" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_LocalCacheInstanceLru_CreatedDate" ON "LocalCacheInstanceLru" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ModelInvokeWarning_CreatedDate" ON "ModelInvokeWarning" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_OpenTelemetryMetric_CreatedDate" ON "OpenTelemetryMetric" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_PatroniClusterEvent_CreatedDate" ON "PatroniClusterEvent" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_PatroniMemberStatus_CreatedDate" ON "PatroniMemberStatus" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_PostgresLogEntry_CreatedDate" ON "PostgresLogEntry" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_PostgresReplicationStatus_CreatedDate" ON "PostgresReplicationStatus" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RespConnectionEvent_CreatedDate" ON "RespConnectionEvent" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RespSlowOperation_CreatedDate" ON "RespSlowOperation" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RoleRegistry_ImportId" ON "RoleRegistry" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RoleRegistryPermission_ImportId" ON "RoleRegistryPermission" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_SessionCaseJournal_CaseWorkflowGuid_CreatedUser" ON "SessionCaseJournal" ("CaseWorkflowGuid", "CreatedUser")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_SessionCaseSearchCompiledSqlExecution_CreatedDate" ON "SessionCaseSearchCompiledSqlExecution" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_UserInTenantSwitchLog_SwitchedDate" ON "UserInTenantSwitchLog" ("SwitchedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_UserRegistry_ImportId" ON "UserRegistry" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistry_ImportId" ON "VisualisationRegistry" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistryDatasource_ImportId" ON "VisualisationRegistryDatasource" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistryDatasourceExecutionLog_CreatedDate" ON "VisualisationRegistryDatasourceExecutionLog" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistryParameter_ImportId" ON "VisualisationRegistryParameter" ("ImportId")"""
        ];

        public override void Up()
        {
            Execute.WithConnection((connection, _) => InvalidIndexRebuilder.Rebuild(connection,
                Statements.Select(statement => statement.Split('"')[1]), Write));

            foreach (var statement in Statements)
            {
                Stage($"building {statement.Split('"')[1]}.");
                Execute.Sql(statement);
            }

            Execute.Sql(
                $"COMMENT ON INDEX \"IX_Archive_Model_ReferenceDate_Hold\" IS '{ArchiveHoldIndexComment.Replace("'", "''")}'");
            Execute.Sql(
                $"COMMENT ON INDEX \"IX_ArchiveKey_EntryGuid_Fk\" IS '{ArchiveKeyForeignKeyIndexComment.Replace("'", "''")}'");
        }

        public override void Down()
        {
        }
    }
}