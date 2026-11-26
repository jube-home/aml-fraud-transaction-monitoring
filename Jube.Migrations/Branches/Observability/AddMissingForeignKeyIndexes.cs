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

using FluentMigrator;

namespace Jube.Migrations.Branches.Observability
{
    [Migration(2026112219000000, TransactionBehavior.None)]
    public class AddMissingForeignKeyIndexes : Migration
    {
        private static readonly string[] Statements =
        [
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKeyVersion_ArchiveKeyId" ON public."ArchiveKeyVersion" ("ArchiveKeyId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveTagVersion_ArchiveTagId" ON public."ArchiveTagVersion" ("ArchiveTagId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveVersion_EntityAnalysisModelId" ON public."ArchiveVersion" ("EntityAnalysisModelId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyTurnCommand_AskJoobyConversationId" ON public."AskJoobyTurnCommand" ("AskJoobyConversationId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyTurnCommand_AskJoobyRunId" ON public."AskJoobyTurnCommand" ("AskJoobyRunId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseFile_CaseId" ON public."CaseFile" ("CaseId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflow_ImportId" ON public."CaseWorkflow" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowAction_ImportId" ON public."CaseWorkflowAction" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowDisplay_ImportId" ON public."CaseWorkflowDisplay" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowFilter_ImportId" ON public."CaseWorkflowFilter" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowForm_ImportId" ON public."CaseWorkflowForm" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowMacro_ImportId" ON public."CaseWorkflowMacro" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowStatus_ImportId" ON public."CaseWorkflowStatus" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseWorkflowXPath_ImportId" ON public."CaseWorkflowXPath" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModel_ImportId" ON public."EntityAnalysisModel" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelAbstractionCalculation_ImportId" ON public."EntityAnalysisModelAbstractionCalculation" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelAbstractionRule_ImportId" ON public."EntityAnalysisModelAbstractionRule" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelActivationRule_ImportId" ON public."EntityAnalysisModelActivationRule" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelActivationRuleOverride_ImportId" ON public."EntityAnalysisModelActivationRuleOverride" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelDictionary_ImportId" ON public."EntityAnalysisModelDictionary" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelDictionaryKvp_ImportId" ON public."EntityAnalysisModelDictionaryKvp" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelGatewayRule_ImportId" ON public."EntityAnalysisModelGatewayRule" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelHttpAdaptation_ImportId" ON public."EntityAnalysisModelHttpAdaptation" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelInlineFunction_ImportId" ON public."EntityAnalysisModelInlineFunction" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelInlineScript_ImportId" ON public."EntityAnalysisModelInlineScript" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelList_ImportId" ON public."EntityAnalysisModelList" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelListValue_ImportId" ON public."EntityAnalysisModelListValue" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelOverride_ImportId" ON public."EntityAnalysisModelOverride" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelRequestXpath_ImportId" ON public."EntityAnalysisModelRequestXpath" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelSanction_ImportId" ON public."EntityAnalysisModelSanction" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelTag_ImportId" ON public."EntityAnalysisModelTag" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelTtlCounter_ImportId" ON public."EntityAnalysisModelTtlCounter" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstance_ExhaustiveInstanceCsvId" ON public."ExhaustiveSearchInstance" ("ExhaustiveInstanceCsvId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstance_ExhaustiveInstanceJsonId" ON public."ExhaustiveSearchInstance" ("ExhaustiveInstanceJsonId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstance_ImportId" ON public."ExhaustiveSearchInstance" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceData_ExhaustiveSearchInstanceId" ON public."ExhaustiveSearchInstanceData" ("ExhaustiveSearchInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceData_ImportId" ON public."ExhaustiveSearchInstanceData" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstance_ImportId" ON public."ExhaustiveSearchInstancePromotedTrialInstance" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstancePredic_698fa3fe" ON public."ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstancePredic_a45cb3a8" ON public."ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ImportId" ON public."ExhaustiveSearchInstancePromotedTrialInstanceRoc" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstanceSensit_d9683aa2" ON public."ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstancePromotedTrialInstanceVariab_980898db" ON public."ExhaustiveSearchInstancePromotedTrialInstanceVariable" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstance_ImportId" ON public."ExhaustiveSearchInstanceTrialInstance" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceActivationFunc_0ad72a98" ON public."ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceSensitivity_ImportId" ON public."ExhaustiveSearchInstanceTrialInstanceSensitivity" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceTopologyTrial_ImportId" ON public."ExhaustiveSearchInstanceTrialInstanceTopologyTrial" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceVariable_Exhau_6ded074a" ON public."ExhaustiveSearchInstanceTrialInstanceVariable" ("ExhaustiveSearchInstanceTrialInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceTrialInstanceVariable_ImportId" ON public."ExhaustiveSearchInstanceTrialInstanceVariable" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariable_CategoricalFieldId" ON public."ExhaustiveSearchInstanceVariable" ("CategoricalFieldId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceId" ON public."ExhaustiveSearchInstanceVariable" ("ExhaustiveSearchInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariable_ImportId" ON public."ExhaustiveSearchInstanceVariable" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableAnomaly_ImportId" ON public."ExhaustiveSearchInstanceVariableAnomaly" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableClassification_ImportId" ON public."ExhaustiveSearchInstanceVariableClassification" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogram_ImportId" ON public."ExhaustiveSearchInstanceVariableHistogram" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogramAnomaly_ImportId" ON public."ExhaustiveSearchInstanceVariableHistogramAnomaly" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogramClass_ImportId" ON public."ExhaustiveSearchInstanceVariableHistogramClass" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableHistogramClassifica_e45a4582" ON public."ExhaustiveSearchInstanceVariableHistogramClassification" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableMultiCollinearity_ImportId" ON public."ExhaustiveSearchInstanceVariableMultiCollinearity" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVariableMultiCollinearity_T_741a1103" ON public."ExhaustiveSearchInstanceVariableMultiCollinearity" ("TestExhaustiveSearchInstanceVariableId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVersion_EntityAnalysisModelId" ON public."ExhaustiveSearchInstanceVersion" ("EntityAnalysisModelId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ExhaustiveSearchInstanceVersion_ExhaustiveSearchInstanceId" ON public."ExhaustiveSearchInstanceVersion" ("ExhaustiveSearchInstanceId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_GraphEdge_FromNodeId" ON public."GraphEdge" ("FromNodeId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_GraphEdge_ToNodeId" ON public."GraphEdge" ("ToNodeId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessInstance_DefinitionVersionId" ON public."ProcessInstance" ("DefinitionVersionId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RoleRegistry_ImportId" ON public."RoleRegistry" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_RoleRegistryPermission_ImportId" ON public."RoleRegistryPermission" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_UserRegistry_ImportId" ON public."UserRegistry" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistry_ImportId" ON public."VisualisationRegistry" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistryDatasource_ImportId" ON public."VisualisationRegistryDatasource" ("ImportId")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistryParameter_ImportId" ON public."VisualisationRegistryParameter" ("ImportId")""",
        ];

        public override void Up()
        {
            foreach (var statement in Statements)
            {
                Execute.Sql(statement);
            }
        }

        public override void Down()
        {
        }
    }
}
