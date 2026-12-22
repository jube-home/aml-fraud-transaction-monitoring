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

using Jube.Service.Agent.Models;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        private static List<ServiceToolDescriptor>? all;

        public static IReadOnlyList<ServiceToolDescriptor> All
        {
            get
            {
                if (all != null)
                {
                    return all;
                }

                var tools = new List<ServiceToolDescriptor>();

                AddCaseWorkflowActionVersionHistory(tools);
                AddCaseWorkflowChecklistItemVersionHistory(tools);
                AddCaseWorkflowChecklistVersionHistory(tools);
                AddCaseWorkflowDisplayVersionHistory(tools);
                AddCaseWorkflowFilterVersionHistory(tools);
                AddCaseWorkflowFormVersionHistory(tools);
                AddCaseWorkflowMacroVersionHistory(tools);
                AddCaseWorkflowStatusVersionHistory(tools);
                AddCaseWorkflowVersionHistory(tools);
                AddCaseWorkflowXPathVersionHistory(tools);
                AddEntityAnalysisModelAbstractionCalculationVersionHistory(tools);
                AddEntityAnalysisModelAbstractionRuleVersionHistory(tools);
                AddEntityAnalysisModelActivationRuleOverrideVersionHistory(tools);
                AddEntityAnalysisModelActivationRuleVersionHistory(tools);
                AddEntityAnalysisModelDictionaryKvpVersionHistory(tools);
                AddEntityAnalysisModelReleaseHookVersionHistory(tools);
                AddEntityAnalysisModelDictionaryVersionHistory(tools);
                AddEntityAnalysisModelGatewayRuleVersionHistory(tools);
                AddEntityAnalysisModelHttpAdaptationVersionHistory(tools);
                AddEntityAnalysisModelGraphRecallVersionHistory(tools);
                AddEntityAnalysisModelSvirfdVersionHistory(tools);
                AddEntityAnalysisModelInlineFunctionVersionHistory(tools);
                AddEntityAnalysisModelInlineScriptVersionHistory(tools);
                AddEntityAnalysisModelListValueVersionHistory(tools);
                AddEntityAnalysisModelListVersionHistory(tools);
                AddEntityAnalysisModelOverrideVersionHistory(tools);
                AddEntityAnalysisModelRequestXpathVersionHistory(tools);
                AddEntityAnalysisModelSanctionVersionHistory(tools);
                AddEntityAnalysisModelResponseElevationRangeVersionHistory(tools);
                AddEntityAnalysisModelTagVersionHistory(tools);
                AddEntityAnalysisModelTtlCounterVersionHistory(tools);
                AddEntityAnalysisModelVersionHistory(tools);
                AddExhaustiveSearchInstanceVersionHistory(tools);
                AddRoleRegistryPermissionVersionHistory(tools);
                AddRoleRegistryVersionHistory(tools);
                AddTenantRegistryVersionHistory(tools);
                AddUserRegistryVersionHistory(tools);
                AddVisualisationRegistryDatasourceVersionHistory(tools);
                AddVisualisationRegistryParameterVersionHistory(tools);
                AddVisualisationRegistryVersionHistory(tools);
                AddEntityAnalysisModel(tools);
                AddPreservation(tools);
                AddEntityAnalysisModelRequestXPath(tools);
                AddEntityAnalysisModelInlineFunction(tools);
                AddEntityAnalysisModelInlineScript(tools);
                AddEntityAnalysisModelGatewayRule(tools);
                AddEntityAnalysisModelSanction(tools);
                AddEntityAnalysisModelTag(tools);
                AddEntityAnalysisModelResponseElevationRange(tools);
                AddEntityAnalysisModelAbstractionRule(tools);
                AddEntityAnalysisModelAbstractionCalculation(tools);
                AddEntityAnalysisModelHttpAdaptation(tools);
                AddExhaustiveSearchInstance(tools);
                AddEntityAnalysisModelActivationRule(tools);
                AddEntityAnalysisInlineScript(tools);
                AddEntityAnalysisModelTtlCounter(tools);
                AddEntityAnalysisModelList(tools);
                AddEntityAnalysisModelListValue(tools);
                AddEntityAnalysisModelDictionary(tools);
                AddEntityAnalysisModelDictionaryKvp(tools);
                AddEntityAnalysisModelOverride(tools);
                AddEntityAnalysisModelActivationRuleOverride(tools);
                AddEntityAnalysisModelReprocessingRule(tools);
                AddEntityAnalysisModelReprocessingRuleInstance(tools);
                AddEntityAnalysisModelStagePerformanceCounter(tools);
                AddEntityAnalysisModelResponseTimePipelineCounter(tools);
                AddEntityAnalysisModelTaskPerformanceCounter(tools);
                AddApplicationLogEntry(tools);
                AddWafAttack(tools);
                AddDotNetRuntimeMetric(tools);
                AddPostgresMetric(tools);
                AddRespMetric(tools);
                AddRespSlowOperation(tools);
                AddRespKeyActivity(tools);
                AddRespConnectionMultiplexerMetric(tools);
                AddPostgresTableStatistics(tools);
                AddPostgresIndexStatistics(tools);
                AddPostgresReplicationStatus(tools);
                AddPostgresLogEntry(tools);
                AddContainerLogEntry(tools);
                AddDockerEvent(tools);
                AddRespSentinelStatus(tools);
                AddRespSentinelEvent(tools);
                AddModelInvokeWarning(tools);
                AddArchiverStagePerformanceCounter(tools);
                AddCaseCreationStagePerformanceCounter(tools);
                AddCaseCreationWarning(tools);
                AddArchiverWarning(tools);
                AddCaptureQueueHealth(tools);
                AddRespConnectionEvent(tools);
                AddRespCallCounter(tools);
                AddEtcdMemberStatus(tools);
                AddPatroniMemberStatus(tools);
                AddEtcdAdministrator(tools);
                AddPatroniAdministrator(tools);
                AddDockerAdministrator(tools);
                AddRespSentinelAdministrator(tools);
                AddEtcdClusterEvent(tools);
                AddRespOrchestratorQuorum(tools);
                AddRespOrchestratorStatus(tools);
                AddRespOrchestratorEvent(tools);
                AddPatroniClusterEvent(tools);
                AddDockerContainerMetric(tools);
                AddDockerHostMetric(tools);
                AddOpenTelemetryMetric(tools);
                AddOpenTelemetryLogCounter(tools);
                AddOpenTelemetryExclude(tools);
                AddOtlpDispatchCounter(tools);
                AddBackgroundJobPerformanceCounter(tools);
                AddDynamicSqlPerformanceCounter(tools);
                AddBackgroundQueuePerformanceCounter(tools);
                AddRespMessageQueuePerformanceCounter(tools);
                AddCachePayloadRemovalBatch(tools);
                AddCachePayloadLatestRemovalBatch(tools);
                AddCacheTtlCounterEntryRemovalBatch(tools);
                AddLocalCacheInstanceKey(tools);
                AddLocalCacheInstanceLru(tools);
                AddHashCacheAssemblyInstanceJournal(tools);
                AddVisualisationRegistryDatasourceExecutionLog(tools);
                AddDynamicSqlQueryLog(tools);
                AddUserLogin(tools);
                AddUserLogout(tools);
                AddPostgresActivity(tools);
                AddPostgresLock(tools);
                AddPostgresStatementStatistics(tools);
                AddHttpProcessingCounter(tools);
                AddEntityAnalysisAsynchronousQueueBalance(tools);
                AddEntityAnalysisModelAsynchronousQueueBalance(tools);
                AddEntityAnalysisModelProcessingCounter(tools);
                AddArchive(tools);
                AddActivationWatcher(tools);
                AddCase(tools);
                AddCaseFile(tools);
                AddCaseResearch(tools);
                AddCaseSuppression(tools);
                AddCaseNote(tools);
                AddCaseTag(tools);
                AddProcessInstance(tools);
                AddProcessDefinition(tools);
                AddProcessHook(tools);
                AddProcessBinding(tools);
                AddCaseDecisionRequest(tools);
                AddProcessMonitoring(tools);
                AddProcessMap(tools);
                AddCaseSimilarity(tools);
                AddEntityAnalysisModelGraphRecall(tools);
                AddEntityAnalysisModelSvirfd(tools);
                AddCaseWorkflow(tools);
                AddCaseWorkflowAction(tools);
                AddCaseWorkflowActionRole(tools);
                AddCaseWorkflowDisplay(tools);
                AddCaseWorkflowDisplayRole(tools);
                AddCaseWorkflowFilter(tools);
                AddCaseWorkflowFilterRole(tools);
                AddCaseWorkflowForm(tools);
                AddCaseWorkflowFormEntry(tools);
                AddCaseWorkflowFormEntryValue(tools);
                AddCaseWorkflowFormRole(tools);
                AddCaseWorkflowFormValidator(tools);
                AddCaseWorkflowChecklistItem(tools);
                AddCaseWorkflowChecklist(tools);
                AddEntityAnalysisModelReleaseHook(tools);
                AddPaymentHold(tools);
                AddCaseHold(tools);
                AddCaseWorkflowMacro(tools);
                AddCaseWorkflowMacroRole(tools);
                AddCaseWorkflowPriority(tools);
                AddCaseWorkflowRole(tools);
                AddCaseWorkflowStatus(tools);
                AddCaseWorkflowStatusRole(tools);
                AddCaseWorkflowXPath(tools);
                AddCaseWorkflowXPathRole(tools);
                AddEntityAnalysisModelRole(tools);
                AddEntityAnalysisModelSynchronisationSchedule(tools);
                AddExhaustiveSearchInstancePromotedTrialInstance(tools);
                AddPermissionSpecification(tools);
                AddRoleRegistry(tools);
                AddRoleRegistryPermission(tools);
                AddSanctionEntrySource(tools);
                AddTenantRegistry(tools);
                AddUserInTenant(tools);
                AddUserRegistry(tools);
                AddUserRegistryApiKey(tools);
                AddVisualisationRegistry(tools);
                AddVisualisationRegistryDatasource(tools);
                AddVisualisationRegistryDatasourceSeries(tools);
                AddVisualisationRegistryParameter(tools);
                AddVisualisationRegistryRole(tools);
                AddCaseByCaseKeyValue(tools);
                AddCaseById(tools);
                AddCaseBySessionCaseSearchCompile(tools);
                AddCaseEventByCaseKeyValue(tools);
                AddCaseJournal(tools);
                AddCaseNoteByCaseKeyValue(tools);
                AddCaseWorkflowFormEntryByCaseKeyValue(tools);
                AddEntityAnalysisModelActivationRuleOverrideQuery(tools);
                AddEntityAnalysisModelSample(tools);
                AddEntityAnalysisModelOverrideQuery(tools);
                AddEntityAnalysisModelSynchronisationNodeStatusEntries(tools);
                AddEntityAnalysisPotentialMultiPartStringNames(tools);
                AddEntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataType(tools);
                AddEntityAnalysisModelNumericRequestXPathNames(tools);
                AddExhaustiveSearchInstancePromotedTrialInstanceConfusion(tools);
                AddExhaustiveSearchInstancePromotedTrialInstanceErrorHistogram(tools);
                AddExhaustiveSearchInstancePromotedTrialInstanceLearningCurve(tools);
                AddExhaustiveSearchInstancePromotedTrialInstancePredictedActual(tools);
                AddExhaustiveSearchInstancePromotedTrialInstanceQuery(tools);
                AddExhaustiveSearchInstancePromotedTrialInstanceRoc(tools);
                AddExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription(tools);
                AddExhaustiveSearchInstancePromotionHistory(tools);
                AddExhaustiveSearchInstanceTrialInstanceVariable(tools);
                AddExhaustiveSearchInstanceTrialInstanceVariableVariance(tools);
                AddExhaustiveSearchInstanceVariable(tools);
                AddExhaustiveSearchInstanceVariableStatistics(tools);
                AddVisualisationRegistryDatasourceCommandExecution(tools);
                AddTreeChildren(tools);
                AddSessionCaseJournal(tools);
                AddSessionCaseSearchCompiledSql(tools);
                AddCaseSearchFilter(tools);
                AddCaseSupervision(tools);
                AddCaseDiary(tools);
                AddCaseSearch(tools);
                AddCaseSummary(tools);
                AddCaseChecklist(tools);
                AddCaseAnalytics(tools);
                AddCaseKeyJournal(tools);
                AddGraphRegistry(tools);
                AddGraphRegistryEdge(tools);
                AddGraphRegistryRole(tools);
                AddGraph(tools);
                AddCompletions(tools);
                AddQueryBuilder(tools);
                AddIcons(tools);
                AddParser(tools);
                AddEntityAnalysisModelInvocationContext(tools);
                AddEntityAnalysisModelHistorySimulation(tools);
                AddEntityAnalysisModelIntegrity(tools);
                AddRuleVocabulary(tools);
                AddEntityAnalysisModelTimeWindow(tools);
                AddEntityAnalysisModelDependency(tools);
                AddEntityAnalysisModelBacktest(tools);
                AddCaseWorkflowDisplayExecution(tools);
                AddCaseWorkflowMacroExecution(tools);
                AddAskJoobyConversation(tools);
                AddAskJoobyRagChunk(tools);
                AddAskJoobyAnalyticsInstance(tools);
                AddAdvancedAnalyticsTrainingData(tools);
                AddAskJoobyAnalyticsModel(tools);
                AddHaProxyReachabilityProbe(tools);
                AddHaProxyServerStatus(tools);
                AddFirstResponderInstance(tools);
                AddFirstResponderThreshold(tools);
                AddAskJoobyModelProfile(tools);
                AddAskJoobyBenchmarkInstance(tools);
                AddHealth(tools);
                AddArchiveKeyReindex(tools);
                AddDefaultProvision(tools);
                AddArchiveKeyStatistics(tools);
                AddSanctionEntryImport(tools);
                AddOverlayNetworkTaskDrift(tools);
                AddExhaustiveSearchInstanceTrialInstanceListQuery(tools);
                AddCaseBulk(tools);
                AddGraphEntityMatch(tools);
                AddCaseLink(tools);
                AddCaseAnalystAssessment(tools);
                AddCaseQaReview(tools);
                AddCaseAgentRun(tools);
                AddCaseAgentReplay(tools);
                AddCaseReport(tools);
                AddCaseReportProfile(tools);
                AddCaseSuppressionCandidates(tools);
                AddEntityRiskRating(tools);
                AddSanctionExemption(tools);
                AddModelGovernance(tools);
                AddCaseWorkflowRiskSummary(tools);
                AddInboundQueueAdmin(tools);
                AddErasure(tools);
                AddProcessSearch(tools);
                AddProcessDecisionLog(tools);
                AddProcessTask(tools);
                AddProcessOffer(tools);
                AddWorkingCalendar(tools);
                AddProcessTrigger(tools);
                AddProcessTool(tools);
                AddProcessDryRun(tools);
                AddProcessBacktest(tools);
                all = tools;

                return all;
            }
        }

        static partial void AddCaseBulk(List<ServiceToolDescriptor> tools);
        static partial void AddGraphEntityMatch(List<ServiceToolDescriptor> tools);
        static partial void AddCaseLink(List<ServiceToolDescriptor> tools);
        static partial void AddCaseAnalystAssessment(List<ServiceToolDescriptor> tools);
        static partial void AddCaseQaReview(List<ServiceToolDescriptor> tools);
        static partial void AddCaseAgentRun(List<ServiceToolDescriptor> tools);
        static partial void AddCaseAgentReplay(List<ServiceToolDescriptor> tools);
        static partial void AddCaseReport(List<ServiceToolDescriptor> tools);
        static partial void AddCaseReportProfile(List<ServiceToolDescriptor> tools);
        static partial void AddCaseSuppressionCandidates(List<ServiceToolDescriptor> tools);
        static partial void AddEntityRiskRating(List<ServiceToolDescriptor> tools);
        static partial void AddSanctionExemption(List<ServiceToolDescriptor> tools);
        static partial void AddModelGovernance(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowRiskSummary(List<ServiceToolDescriptor> tools);
        static partial void AddInboundQueueAdmin(List<ServiceToolDescriptor> tools);
        static partial void AddErasure(List<ServiceToolDescriptor> tools);
        static partial void AddProcessSearch(List<ServiceToolDescriptor> tools);
        static partial void AddProcessDecisionLog(List<ServiceToolDescriptor> tools);
        static partial void AddProcessTask(List<ServiceToolDescriptor> tools);
        static partial void AddProcessOffer(List<ServiceToolDescriptor> tools);
        static partial void AddWorkingCalendar(List<ServiceToolDescriptor> tools);
        static partial void AddProcessTrigger(List<ServiceToolDescriptor> tools);
        static partial void AddProcessTool(List<ServiceToolDescriptor> tools);
        static partial void AddProcessDryRun(List<ServiceToolDescriptor> tools);
        static partial void AddProcessBacktest(List<ServiceToolDescriptor> tools);
        static partial void AddCaseTag(List<ServiceToolDescriptor> tools);
        static partial void AddProcessInstance(List<ServiceToolDescriptor> tools);
        static partial void AddProcessDefinition(List<ServiceToolDescriptor> tools);
        static partial void AddProcessHook(List<ServiceToolDescriptor> tools);

        static partial void AddProcessBinding(List<ServiceToolDescriptor> tools);

        static partial void AddCaseDecisionRequest(List<ServiceToolDescriptor> tools);
        static partial void AddProcessMonitoring(List<ServiceToolDescriptor> tools);
        static partial void AddProcessMap(List<ServiceToolDescriptor> tools);
        static partial void AddCaseSimilarity(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelGraphRecall(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelSvirfd(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelInvocationContext(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelHistorySimulation(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelIntegrity(List<ServiceToolDescriptor> tools);
        static partial void AddRuleVocabulary(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelTimeWindow(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelDependency(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelBacktest(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowActionVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowChecklistItemVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowChecklistVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowDisplayVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFilterVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFormVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowMacroVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelReleaseHookVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowStatusVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowXPathVersionHistory(List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisModelAbstractionCalculationVersionHistory(
            List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisModelAbstractionRuleVersionHistory(List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisModelActivationRuleOverrideVersionHistory(
            List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisModelActivationRuleVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelDictionaryKvpVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelDictionaryVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelGatewayRuleVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelHttpAdaptationVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelGraphRecallVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelSvirfdVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelInlineFunctionVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelInlineScriptVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelListValueVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelListVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelOverrideVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelRequestXpathVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelSanctionVersionHistory(List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisModelResponseElevationRangeVersionHistory(
            List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisModelTagVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelTtlCounterVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstanceVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddRoleRegistryPermissionVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddRoleRegistryVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddTenantRegistryVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddUserRegistryVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryDatasourceVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryParameterVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryVersionHistory(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModel(List<ServiceToolDescriptor> tools);
        static partial void AddPreservation(List<ServiceToolDescriptor> tools);
        static partial void AddAskJoobyAnalyticsInstance(List<ServiceToolDescriptor> tools);
        static partial void AddAdvancedAnalyticsTrainingData(List<ServiceToolDescriptor> tools);
        static partial void AddAskJoobyAnalyticsModel(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelRequestXPath(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelInlineFunction(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelInlineScript(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelGatewayRule(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelSanction(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelTag(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelResponseElevationRange(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelAbstractionRule(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelAbstractionCalculation(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelHttpAdaptation(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstance(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelActivationRule(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisInlineScript(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelTtlCounter(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelList(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelListValue(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelDictionary(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelDictionaryKvp(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelOverride(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelActivationRuleOverride(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelReprocessingRule(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelReprocessingRuleInstance(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelStagePerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelResponseTimePipelineCounter(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelTaskPerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddApplicationLogEntry(List<ServiceToolDescriptor> tools);
        static partial void AddWafAttack(List<ServiceToolDescriptor> tools);
        static partial void AddDotNetRuntimeMetric(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresMetric(List<ServiceToolDescriptor> tools);
        static partial void AddRespMetric(List<ServiceToolDescriptor> tools);
        static partial void AddRespSlowOperation(List<ServiceToolDescriptor> tools);
        static partial void AddRespKeyActivity(List<ServiceToolDescriptor> tools);
        static partial void AddRespConnectionMultiplexerMetric(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresTableStatistics(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresIndexStatistics(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresReplicationStatus(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresLogEntry(List<ServiceToolDescriptor> tools);
        static partial void AddContainerLogEntry(List<ServiceToolDescriptor> tools);
        static partial void AddDockerEvent(List<ServiceToolDescriptor> tools);
        static partial void AddRespSentinelStatus(List<ServiceToolDescriptor> tools);
        static partial void AddRespSentinelEvent(List<ServiceToolDescriptor> tools);
        static partial void AddModelInvokeWarning(List<ServiceToolDescriptor> tools);
        static partial void AddArchiverStagePerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddCaseCreationStagePerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddCaseCreationWarning(List<ServiceToolDescriptor> tools);
        static partial void AddArchiverWarning(List<ServiceToolDescriptor> tools);
        static partial void AddCaptureQueueHealth(List<ServiceToolDescriptor> tools);
        static partial void AddRespConnectionEvent(List<ServiceToolDescriptor> tools);
        static partial void AddRespCallCounter(List<ServiceToolDescriptor> tools);
        static partial void AddEtcdMemberStatus(List<ServiceToolDescriptor> tools);
        static partial void AddPatroniMemberStatus(List<ServiceToolDescriptor> tools);
        static partial void AddEtcdAdministrator(List<ServiceToolDescriptor> tools);
        static partial void AddPatroniAdministrator(List<ServiceToolDescriptor> tools);
        static partial void AddDockerAdministrator(List<ServiceToolDescriptor> tools);
        static partial void AddRespSentinelAdministrator(List<ServiceToolDescriptor> tools);
        static partial void AddEtcdClusterEvent(List<ServiceToolDescriptor> tools);

        static partial void AddRespOrchestratorQuorum(List<ServiceToolDescriptor> tools);

        static partial void AddRespOrchestratorStatus(List<ServiceToolDescriptor> tools);

        static partial void AddRespOrchestratorEvent(List<ServiceToolDescriptor> tools);
        static partial void AddPatroniClusterEvent(List<ServiceToolDescriptor> tools);
        static partial void AddDockerContainerMetric(List<ServiceToolDescriptor> tools);
        static partial void AddDockerHostMetric(List<ServiceToolDescriptor> tools);
        static partial void AddOpenTelemetryMetric(List<ServiceToolDescriptor> tools);
        static partial void AddOpenTelemetryLogCounter(List<ServiceToolDescriptor> tools);
        static partial void AddOpenTelemetryExclude(List<ServiceToolDescriptor> tools);
        static partial void AddOtlpDispatchCounter(List<ServiceToolDescriptor> tools);
        static partial void AddBackgroundJobPerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddDynamicSqlPerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddBackgroundQueuePerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddRespMessageQueuePerformanceCounter(List<ServiceToolDescriptor> tools);
        static partial void AddCachePayloadRemovalBatch(List<ServiceToolDescriptor> tools);
        static partial void AddCachePayloadLatestRemovalBatch(List<ServiceToolDescriptor> tools);
        static partial void AddCacheTtlCounterEntryRemovalBatch(List<ServiceToolDescriptor> tools);
        static partial void AddLocalCacheInstanceKey(List<ServiceToolDescriptor> tools);
        static partial void AddLocalCacheInstanceLru(List<ServiceToolDescriptor> tools);
        static partial void AddHashCacheAssemblyInstanceJournal(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryDatasourceExecutionLog(List<ServiceToolDescriptor> tools);
        static partial void AddDynamicSqlQueryLog(List<ServiceToolDescriptor> tools);
        static partial void AddUserLogin(List<ServiceToolDescriptor> tools);
        static partial void AddUserLogout(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresActivity(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresLock(List<ServiceToolDescriptor> tools);
        static partial void AddPostgresStatementStatistics(List<ServiceToolDescriptor> tools);
        static partial void AddHttpProcessingCounter(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisAsynchronousQueueBalance(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelAsynchronousQueueBalance(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelProcessingCounter(List<ServiceToolDescriptor> tools);
        static partial void AddArchive(List<ServiceToolDescriptor> tools);
        static partial void AddActivationWatcher(List<ServiceToolDescriptor> tools);
        static partial void AddCase(List<ServiceToolDescriptor> tools);
        static partial void AddCaseFile(List<ServiceToolDescriptor> tools);
        static partial void AddCaseResearch(List<ServiceToolDescriptor> tools);
        static partial void AddCaseSuppression(List<ServiceToolDescriptor> tools);
        static partial void AddCaseNote(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflow(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowAction(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowActionRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowDisplay(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowDisplayRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFilter(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFilterRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowForm(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFormEntry(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFormEntryValue(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFormRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFormValidator(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowChecklistItem(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowChecklist(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelReleaseHook(List<ServiceToolDescriptor> tools);
        static partial void AddPaymentHold(List<ServiceToolDescriptor> tools);
        static partial void AddCaseHold(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowMacro(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowMacroRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowPriority(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowStatus(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowStatusRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowXPath(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowXPathRole(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelRole(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelSynchronisationSchedule(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstancePromotedTrialInstance(List<ServiceToolDescriptor> tools);
        static partial void AddPermissionSpecification(List<ServiceToolDescriptor> tools);
        static partial void AddRoleRegistry(List<ServiceToolDescriptor> tools);
        static partial void AddRoleRegistryPermission(List<ServiceToolDescriptor> tools);
        static partial void AddSanctionEntrySource(List<ServiceToolDescriptor> tools);
        static partial void AddTenantRegistry(List<ServiceToolDescriptor> tools);
        static partial void AddUserInTenant(List<ServiceToolDescriptor> tools);
        static partial void AddUserRegistry(List<ServiceToolDescriptor> tools);
        static partial void AddUserRegistryApiKey(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistry(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryDatasource(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryDatasourceSeries(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryParameter(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryRole(List<ServiceToolDescriptor> tools);
        static partial void AddCaseByCaseKeyValue(List<ServiceToolDescriptor> tools);
        static partial void AddCaseById(List<ServiceToolDescriptor> tools);
        static partial void AddCaseBySessionCaseSearchCompile(List<ServiceToolDescriptor> tools);
        static partial void AddCaseEventByCaseKeyValue(List<ServiceToolDescriptor> tools);
        static partial void AddCaseJournal(List<ServiceToolDescriptor> tools);
        static partial void AddCaseNoteByCaseKeyValue(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowFormEntryByCaseKeyValue(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelActivationRuleOverrideQuery(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelSample(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelOverrideQuery(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisModelSynchronisationNodeStatusEntries(List<ServiceToolDescriptor> tools);
        static partial void AddEntityAnalysisPotentialMultiPartStringNames(List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataType(
            List<ServiceToolDescriptor> tools);

        static partial void AddEntityAnalysisModelNumericRequestXPathNames(List<ServiceToolDescriptor> tools);

        static partial void
            AddExhaustiveSearchInstancePromotedTrialInstanceConfusion(List<ServiceToolDescriptor> tools);

        static partial void AddExhaustiveSearchInstancePromotedTrialInstanceErrorHistogram(
            List<ServiceToolDescriptor> tools);

        static partial void AddExhaustiveSearchInstancePromotedTrialInstanceLearningCurve(
            List<ServiceToolDescriptor> tools);

        static partial void AddExhaustiveSearchInstancePromotedTrialInstancePredictedActual(
            List<ServiceToolDescriptor> tools);

        static partial void AddExhaustiveSearchInstancePromotedTrialInstanceQuery(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstancePromotedTrialInstanceRoc(List<ServiceToolDescriptor> tools);

        static partial void AddExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription(
            List<ServiceToolDescriptor> tools);

        static partial void AddExhaustiveSearchInstancePromotionHistory(List<ServiceToolDescriptor> tools);

        static partial void AddExhaustiveSearchInstanceTrialInstanceVariable(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstanceTrialInstanceVariableVariance(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstanceVariable(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstanceVariableStatistics(List<ServiceToolDescriptor> tools);
        static partial void AddVisualisationRegistryDatasourceCommandExecution(List<ServiceToolDescriptor> tools);
        static partial void AddTreeChildren(List<ServiceToolDescriptor> tools);
        static partial void AddSessionCaseJournal(List<ServiceToolDescriptor> tools);
        static partial void AddSessionCaseSearchCompiledSql(List<ServiceToolDescriptor> tools);
        static partial void AddCaseSearchFilter(List<ServiceToolDescriptor> tools);
        static partial void AddCaseSupervision(List<ServiceToolDescriptor> tools);
        static partial void AddCaseDiary(List<ServiceToolDescriptor> tools);
        static partial void AddCaseSearch(List<ServiceToolDescriptor> tools);
        static partial void AddCaseSummary(List<ServiceToolDescriptor> tools);
        static partial void AddCaseChecklist(List<ServiceToolDescriptor> tools);
        static partial void AddCaseAnalytics(List<ServiceToolDescriptor> tools);

        static partial void AddCaseKeyJournal(List<ServiceToolDescriptor> tools);
        static partial void AddGraphRegistry(List<ServiceToolDescriptor> tools);
        static partial void AddGraphRegistryEdge(List<ServiceToolDescriptor> tools);
        static partial void AddGraphRegistryRole(List<ServiceToolDescriptor> tools);
        static partial void AddGraph(List<ServiceToolDescriptor> tools);
        static partial void AddCompletions(List<ServiceToolDescriptor> tools);
        static partial void AddQueryBuilder(List<ServiceToolDescriptor> tools);
        static partial void AddIcons(List<ServiceToolDescriptor> tools);
        static partial void AddParser(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowDisplayExecution(List<ServiceToolDescriptor> tools);
        static partial void AddCaseWorkflowMacroExecution(List<ServiceToolDescriptor> tools);
        static partial void AddAskJoobyConversation(List<ServiceToolDescriptor> tools);
        static partial void AddAskJoobyRagChunk(List<ServiceToolDescriptor> tools);
        static partial void AddHaProxyReachabilityProbe(List<ServiceToolDescriptor> tools);
        static partial void AddHaProxyServerStatus(List<ServiceToolDescriptor> tools);
        static partial void AddFirstResponderInstance(List<ServiceToolDescriptor> tools);
        static partial void AddFirstResponderThreshold(List<ServiceToolDescriptor> tools);
        static partial void AddAskJoobyModelProfile(List<ServiceToolDescriptor> tools);
        static partial void AddAskJoobyBenchmarkInstance(List<ServiceToolDescriptor> tools);
        static partial void AddHealth(List<ServiceToolDescriptor> tools);
        static partial void AddArchiveKeyReindex(List<ServiceToolDescriptor> tools);
        static partial void AddDefaultProvision(List<ServiceToolDescriptor> tools);
        static partial void AddArchiveKeyStatistics(List<ServiceToolDescriptor> tools);
        static partial void AddSanctionEntryImport(List<ServiceToolDescriptor> tools);
        static partial void AddOverlayNetworkTaskDrift(List<ServiceToolDescriptor> tools);
        static partial void AddExhaustiveSearchInstanceTrialInstanceListQuery(List<ServiceToolDescriptor> tools);
    }
}