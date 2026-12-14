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

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.Service.Agent.Models;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Agent.ServiceToolCatalogue;
using Xunit;

namespace Jube.Test.Service.Agent
{
    [Trait("Category", "Unit")]
    public sealed class AddedToolDescriptionTests
    {
        private static readonly string[] addedTools =
        [
            "CaseChecklistGetHistory",
            "CaseChecklistOverride",
            "CaseSupervisionTakeOver",
            "CaseSupervisionSetLegalHold",
            "CaseSupervisionGetLegalHold",
            "CaseBulkClose",
            "CaseBulkReassign",
            "CaseSearchWorkflows",
            "GraphEntityMatchList",
            "GraphEntityMatchListByNodeId",
            "GraphEntityMatchDecide",
            "CaseLinkListByCaseId",
            "CaseLinkLink",
            "CaseLinkUnlink",
            "CaseAnalystAssessmentList",
            "CaseAnalystAssessmentRecord",
            "CaseAnalystAssessmentWithdraw",
            "CaseQaReviewList",
            "CaseQaReviewSubmit",
            "CaseAgentRunListByCaseId",
            "CaseAgentReplayStart",
            "CaseAgentReplayList",
            "CaseAgentReplayGet",
            "CaseAgentReplayCompare",
            "CaseAgentReplayListResults",
            "CaseAgentReplayListNotes",
            "CaseAgentReplaySetDisposition",
            "CaseAgentReplayAddNote",
            "CaseReportListByCaseId",
            "CaseReportListAwaitingApproval",
            "CaseReportGet",
            "CaseReportStart",
            "CaseReportSave",
            "CaseReportBuildXml",
            "CaseReportRequestApproval",
            "CaseReportWithdraw",
            "CaseReportNewVersion",
            "CaseReportRecordSubmission",
            "CaseReportRecordFeedback",
            "CaseReportProfileList",
            "CaseReportProfileGet",
            "CaseReportProfileImport",
            "CaseSuppressionGet",
            "CaseSuppressionListAwaiting",
            "CaseSuppressionGetVersions",
            "CaseSuppressionCandidatesListKeys",
            "CaseSuppressionCandidatesListInForce",
            "CaseSuppressionCandidatesGetReasonDraft",
            "EntityRiskRatingGet",
            "EntityRiskRatingListDue",
            "EntityRiskRatingListPending",
            "EntityRiskRatingSet",
            "EntityRiskRatingRetract",
            "EntityRiskRatingImport",
            "SanctionExemptionList",
            "SanctionExemptionRequest",
            "SanctionExemptionRetract",
            "CaseSuppressionCandidatesListValues",
            "CaseSuppressionCandidatesListTransactions",
            "ModelGovernanceList",
            "ModelGovernanceGet",
            "ModelGovernanceSet",
            "InboundQueueAdminGetDepth",
            "InboundQueueAdminListDead",
            "InboundQueueAdminRequeue",
            "InboundQueueAdminDelete",
            "ErasureList",
            "ErasurePreview",
            "ErasureRequest",
            "ErasureRetract",
            "CaseDecisionRequestGetDetail",
            "CaseDecisionRequestListWaiting",
            "CaseDecisionRequestWithdraw",
            "ProcessSearchList",
            "ProcessSearchGetStatistics",
            "ProcessDecisionLogList",
            "ProcessTaskList",
            "ProcessTaskGetDiagram",
            "ProcessDefinitionGetVersion",
            "ProcessDefinitionListCaseForms",
            "ProcessDefinitionGetElementTemplates",
            "ProcessDefinitionSubmit",
            "ProcessDefinitionRetract",
            "ProcessDefinitionRetire",
            "ProcessHookGet",
            "ProcessHookSave",
            "ProcessHookDelete",
            "ProcessBindingListByEntityGuid",
            "ProcessBindingListProcessesByEntityGuid",
            "ProcessHookListProcesses",
            "ProcessHookListByCaseWorkflowId",
            "ProcessBindingGetById",
            "ProcessBindingListDecisions",
            "ProcessBindingListProcesses",
            "ProcessBindingSave",
            "ProcessBindingDeleteById",
            "ProcessOfferListByEntity",
            "ProcessOfferForCase",
            "ProcessOfferReplace",
            "WorkingCalendarGet",
            "WorkingCalendarReplace",
            "ProcessTriggerListByDefinitionKey",
            "ProcessTriggerAddHook",
            "ProcessToolList",
            "ProcessDryRunRun",
            "ProcessBacktestListScopes",
            "ProcessBacktestRun",
            "ProcessDryRunRunVersion",
            "ProcessBacktestRunVersion",
            "ProcessInstanceCancel",
            "ProcessInstanceRetryIncident",
            "ProcessMonitoringRequeueOutbox",
            "EntityAnalysisModelOverrideResubmit",
            "EntityAnalysisModelOverrideRetract",
            "EntityAnalysisModelActivationRuleOverrideResubmit",
            "EntityAnalysisModelActivationRuleOverrideRetract",
            "CaseWorkflowActionListVersions",
            "CaseWorkflowChecklistItemListVersions",
            "CaseWorkflowChecklistListVersions",
            "CaseWorkflowDisplayListVersions",
            "CaseWorkflowFilterListVersions",
            "CaseWorkflowFormListVersions",
            "CaseWorkflowMacroListVersions",
            "EntityAnalysisModelReleaseHookListVersions",
            "CaseWorkflowStatusListVersions",
            "CaseWorkflowListVersions",
            "CaseWorkflowXPathListVersions",
            "EntityAnalysisModelAbstractionCalculationListVersions",
            "EntityAnalysisModelAbstractionRuleListVersions",
            "EntityAnalysisModelActivationRuleOverrideListVersions",
            "EntityAnalysisModelActivationRuleListVersions",
            "EntityAnalysisModelDictionaryKvpListVersions",
            "EntityAnalysisModelDictionaryListVersions",
            "EntityAnalysisModelGatewayRuleListVersions",
            "EntityAnalysisModelHttpAdaptationListVersions",
            "EntityAnalysisModelGraphRecallListVersions",
            "EntityAnalysisModelSvirfdListVersions",
            "EntityAnalysisModelInlineFunctionListVersions",
            "EntityAnalysisModelInlineScriptListVersions",
            "EntityAnalysisModelListValueListVersions",
            "EntityAnalysisModelListListVersions",
            "EntityAnalysisModelOverrideListVersions",
            "EntityAnalysisModelRequestXPathListVersions",
            "EntityAnalysisModelSanctionListVersions",
            "EntityAnalysisModelResponseElevationRangeListVersions",
            "EntityAnalysisModelTagListVersions",
            "EntityAnalysisModelTtlCounterListVersions",
            "EntityAnalysisModelListVersions",
            "ExhaustiveSearchInstanceListVersions",
            "RoleRegistryPermissionListVersions",
            "RoleRegistryListVersions",
            "TenantRegistryListVersions",
            "UserRegistryListVersions",
            "VisualisationRegistryDatasourceListVersions",
            "VisualisationRegistryParameterListVersions",
            "VisualisationRegistryListVersions",
            "EntityAnalysisModelUnlock",
            "EntityAnalysisModelActivationRuleSaveShadowVariant",
            "VisualisationRegistryDatasourceCheckSql",
            "PreservationSummary",
            "ProcessMapGet",
            "ProcessMapGetByCaseWorkflowGuid",
            "ProcessMapListCaseStates"
        ];

        public static IEnumerable<object[]> AddedTools()
        {
            return addedTools.Select(name => new object[] { name });
        }

        [Theory]
        [MemberData(nameof(AddedTools))]
        public void TheToolMethodIsDescribedWellEnoughToChooseBy(string tool)
        {
            var description = ServiceOperationIndex.Get(tool).Method.GetCustomAttribute<DescriptionAttribute>();

            description.Should().NotBeNull(tool);
            description!.Description.Length.Should().BeGreaterThan(60, tool);
            description.Description.Should().NotStartWith(tool, "a description that restates the name says nothing");
        }

        [Theory]
        [MemberData(nameof(AddedTools))]
        public void EveryParameterOfTheToolIsDescribed(string tool)
        {
            var undescribed = ServiceOperationIndex.Get(tool).Method.GetParameters()
                .Where(p => p.ParameterType != typeof(CancellationToken))
                .Where(p => p.GetCustomAttribute<DescriptionAttribute>() is null)
                .Select(p => p.Name).ToList();

            undescribed.Should().BeEmpty(tool);
        }

        [Theory]
        [MemberData(nameof(AddedTools))]
        public void TheCatalogueAndTheMethodAgreeOnTheFlagsTheHostAsksFirstOn(string tool)
        {
            var descriptor = ServiceToolCatalogue.All.Single(t => t.Name == tool);
            var attribute = ServiceOperationIndex.Get(tool).Operation;

            descriptor.Kind.Should().Be(attribute.Kind, tool);
            descriptor.Idempotent.Should().Be(attribute.Idempotent, tool);
            descriptor.Destructive.Should().Be(attribute.Destructive, tool);

            if (descriptor.Kind == OperationKind.Delete)
            {
                descriptor.Destructive.Should().BeTrue("a delete is irreversible: " + tool);
            }

            if (descriptor.Kind == OperationKind.Read)
            {
                descriptor.Idempotent.Should().BeTrue("a read changes nothing, so a repeat is the same: " + tool);
            }
        }

        [Theory]
        [MemberData(nameof(AddedTools))]
        public void TheToolIsHeldByALeafAndAChangeByExactlyOne(string tool)
        {
            var holders = AgentDefinitions.HierarchyToolNames.Where(p => p.Value.Contains(tool))
                .Select(p => p.Key).ToList();

            holders.Should().NotBeEmpty(tool);

            if (ServiceToolCatalogue.All.Single(t => t.Name == tool).Kind != OperationKind.Read)
            {
                holders.Should().ContainSingle(tool);
            }
        }

        [Theory]
        [MemberData(nameof(AddedTools))]
        public void TheDescriptorTakesItsPermissionsFromTheServiceItsRouteUses(string tool)
        {
            var descriptor = ServiceToolCatalogue.All.Single(t => t.Name == tool);
            var serviceType = ServiceOperationIndex.Get(tool).ServiceType;

            var field = serviceType.GetProperty("RequiredPermissions",
                BindingFlags.Public | BindingFlags.Static);

            if (field is not null)
            {
                descriptor.RequiredPermissions.Should().BeEquivalentTo((IEnumerable<int>)field.GetValue(null)!,
                    tool);
            }
            else
            {
                descriptor.RequiredPermissions.Should().NotBeEmpty(tool);
            }
        }
    }
}
