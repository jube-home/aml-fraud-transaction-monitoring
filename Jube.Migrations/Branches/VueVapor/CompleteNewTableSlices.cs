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

namespace Jube.Migrations.Branches.VueVapor
{
    [Migration(2026112321000000)]
    public class CompleteNewTableSlices : Migration
    {
        public override void Up()
        {
            AddEntityAnalysisModelIdIndexToEntityAnalysisModelSynchronisationSchedule();
            AddCaseReportIdIndexToCaseReportApproval();
            AddCaseReportIdIndexToCaseReportFeedback();
            AddTenantRegistryIdIndexToAskJoobySettingVersion();
            AddTenantRegistryIdIndexToAskJoobyPromptAdditionVersion();
            AddBindingIdIndexToProcessHook();
            AddHookIdIndexToProcessInstance();

            DescribeCaseAgentReplay();
            DescribeCaseChecklistOverride();
            DescribeCaseDecisionRequest();
            DescribeCaseReportApproval();
            DescribeCaseReportFeedback();
            DescribeCaseServiceLevelBreach();
            DescribeCaseSuppression();
            DescribeCaseSuppressionApproval();
            DescribeCaseSuppressionTarget();
            DescribeCaseSuppressionTransaction();
            DescribeCaseTag();
            DescribeCaseWorkflowChecklist();
            DescribeCaseWorkflowChecklistItem();
            DescribeCaseWorkflowDispatch();
            DescribeCaseWorkflowFormValidator();
            DescribeCaseWorkflowReleaseHook();
            DescribeEntityAnalysisModelGraphRecall();
            DescribeEntityAnalysisModelResponseElevationRange();
            DescribeEntityAnalysisModelSvirfd();
            DescribeGraphBuildState();
            DescribeGraphCommunity();
            DescribeGraphEdge();
            DescribeGraphEdgeEvent();
            DescribeGraphExploration();
            DescribeGraphNodeTag();
            DescribeGraphPattern();
            DescribeGraphPatternNode();
            DescribeGraphRegistry();
            DescribeGraphRegistryEdge();
            DescribeGraphRegistryRole();
            DescribeModelDriftObservation();
            DescribeProcessBinding();
            DescribeProcessDefinition();
            DescribeProcessEmission();
            DescribeProcessHook();
            DescribeProcessInstance();
            DescribeProcessOutbox();
            DescribeProcessStepLedger();
            DescribeProcessTaskClaim();
            DescribeProcessTaskCompletion();
            DescribeSanctionExemption();
            DescribeSanctionRescreenHit();
            DescribeSanctionRescreenRun();
            DescribeProcessDefinitionVersion();
            DescribeParentOfVersionTables();

            CorrectEnumerationCommentsOnProcessBinding();
            CorrectEnumerationCommentOnUserNotification();
            CorrectEnumerationCommentOnCaseSimilarityComponent();
            CorrectEnumerationCommentOnProcessDefinitionVersion();

            CopyColumnCommentsToVersionTables();
        }

        public override void Down()
        {
        }

        private void AddEntityAnalysisModelIdIndexToEntityAnalysisModelSynchronisationSchedule()
        {
            Execute.Sql("""CREATE INDEX IF NOT EXISTS "IX_EntityAnalysisModelSynchronisationSchedule_ModelId" ON "EntityAnalysisModelSynchronisationSchedule" ("EntityAnalysisModelId")""");
        }

        private void AddCaseReportIdIndexToCaseReportApproval()
        {
            Execute.Sql("""CREATE INDEX IF NOT EXISTS "IX_CaseReportApproval_CaseReportId" ON "CaseReportApproval" ("CaseReportId")""");
        }

        private void AddCaseReportIdIndexToCaseReportFeedback()
        {
            Execute.Sql("""CREATE INDEX IF NOT EXISTS "IX_CaseReportFeedback_CaseReportId" ON "CaseReportFeedback" ("CaseReportId")""");
        }

        private void AddTenantRegistryIdIndexToAskJoobySettingVersion()
        {
            Execute.Sql("""CREATE INDEX IF NOT EXISTS "IX_AskJoobySettingVersion_TenantRegistryId" ON "AskJoobySettingVersion" ("TenantRegistryId")""");
        }

        private void AddTenantRegistryIdIndexToAskJoobyPromptAdditionVersion()
        {
            Execute.Sql("""CREATE INDEX IF NOT EXISTS "IX_AskJoobyPromptAdditionVersion_TenantRegistryId" ON "AskJoobyPromptAdditionVersion" ("TenantRegistryId")""");
        }

        private void AddBindingIdIndexToProcessHook()
        {
            Execute.Sql("""CREATE INDEX IF NOT EXISTS "IX_ProcessHook_BindingId" ON "ProcessHook" ("BindingId")""");
        }

        private void AddHookIdIndexToProcessInstance()
        {
            Execute.Sql("""CREATE INDEX IF NOT EXISTS "IX_ProcessInstance_HookId" ON "ProcessInstance" ("HookId")""");
        }

        private void DescribeCaseAgentReplay()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseAgentReplay"."StartedDate" IS 'When the job began the replay (UTC). Null while it is pending.';
                COMMENT ON COLUMN "CaseAgentReplay"."CompletedDate" IS 'When the replay finished or failed (UTC). Null until then.';
                """);
        }

        private void DescribeCaseChecklistOverride()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseChecklistOverride"."CaseId" IS 'The case the grant is for, matching Case.Id.';
                COMMENT ON COLUMN "CaseChecklistOverride"."GrantedDate" IS 'When the supervisor granted the override (UTC).';
                """);
        }

        private void DescribeCaseDecisionRequest()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseDecisionRequest"."CaseId" IS 'The case the decision is about, matching Case.Id.';
                COMMENT ON COLUMN "CaseDecisionRequest"."Requester" IS 'The user who asked for the decision.';
                COMMENT ON COLUMN "CaseDecisionRequest"."ProcessInstanceId" IS 'The ProcessInstance.Id of the process driving the decision. Null when no process is.';
                COMMENT ON COLUMN "CaseDecisionRequest"."DecidedUser" IS 'Who or what decided the request, once it is no longer pending.';
                COMMENT ON COLUMN "CaseDecisionRequest"."DecidedDate" IS 'When the request stopped being pending (UTC). Null while it is pending.';
                COMMENT ON COLUMN "CaseDecisionRequest"."DecisionReason" IS 'The reason given when the request was rejected, withdrawn or expired.';
                """);
        }

        private void DescribeCaseReportApproval()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseReportApproval"."CaseReportId" IS 'The report the decision is about, matching CaseReport.Id.';
                COMMENT ON COLUMN "CaseReportApproval"."ReportVersion" IS 'The version of the report that was decided.';
                """);
        }

        private void DescribeCaseReportFeedback()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseReportFeedback"."CaseReportId" IS 'The report the feedback is about, matching CaseReport.Id.';
                COMMENT ON COLUMN "CaseReportFeedback"."ReportVersion" IS 'The version of the report the feedback is about.';
                COMMENT ON COLUMN "CaseReportFeedback"."RecordedUser" IS 'The user who recorded the feedback.';
                """);
        }

        private void DescribeCaseServiceLevelBreach()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseServiceLevelBreach"."CaseId" IS 'The case that breached, matching Case.Id.';
                """);
        }

        private void DescribeCaseSuppression()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseSuppression"."DecidedDate" IS 'When the request was approved or rejected (UTC). Null while it is undecided.';
                """);
        }

        private void DescribeCaseSuppressionApproval()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseSuppressionApproval"."CaseSuppressionId" IS 'The request the decision is about, matching CaseSuppression.Id.';
                """);
        }

        private void DescribeCaseSuppressionTarget()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseSuppressionTarget"."CaseSuppressionId" IS 'The request the target belongs to, matching CaseSuppression.Id.';
                COMMENT ON COLUMN "CaseSuppressionTarget"."AppliedDate" IS 'When the override was created from the target (UTC). Null until the request is applied.';
                """);
        }

        private void DescribeCaseSuppressionTransaction()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseSuppressionTransaction"."CaseSuppressionId" IS 'The request the transaction is evidence for, matching CaseSuppression.Id.';
                """);
        }

        private void DescribeCaseTag()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseTag"."CaseId" IS 'The case the tag is applied to, matching Case.Id.';
                """);
        }

        private void DescribeCaseWorkflowChecklist()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseWorkflowChecklist"."CaseWorkflowStatusGuid" IS 'Guid of the Case Workflow Status that carries the checklist.';
                COMMENT ON COLUMN "CaseWorkflowChecklist"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeCaseWorkflowChecklistItem()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseWorkflowChecklistItem"."CaseWorkflowChecklistGuid" IS 'Guid of the checklist that carries the item.';
                COMMENT ON COLUMN "CaseWorkflowChecklistItem"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeCaseWorkflowDispatch()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseWorkflowDispatch"."CaseId" IS 'The case the call was fired for, matching Case.Id.';
                COMMENT ON COLUMN "CaseWorkflowDispatch"."CaseKey" IS 'The key name of the case the call was fired for, as on Case.';
                COMMENT ON COLUMN "CaseWorkflowDispatch"."CaseKeyValue" IS 'The key value of the case the call was fired for, as on Case.';
                COMMENT ON COLUMN "CaseWorkflowDispatch"."SourceName" IS 'Name of the Form, Macro, Action or Status that fired the call, as it was at the time.';
                COMMENT ON COLUMN "CaseWorkflowDispatch"."Subject" IS 'The rendered subject, for an email.';
                COMMENT ON COLUMN "CaseWorkflowDispatch"."CorrelationId" IS 'The correlation id sent with an HTTP call, so the call can be found at the other end.';
                COMMENT ON COLUMN "CaseWorkflowDispatch"."ResponseStatus" IS 'The HTTP status the provider or endpoint answered with. Null when it did not answer.';
                COMMENT ON COLUMN "CaseWorkflowDispatch"."Detail" IS 'Why the call failed or was refused. Null when it was sent.';
                """);
        }

        private void DescribeCaseWorkflowFormValidator()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseWorkflowFormValidator"."CaseWorkflowFormGuid" IS 'Guid of the Case Workflow Form whose submission the validator checks.';
                COMMENT ON COLUMN "CaseWorkflowFormValidator"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeCaseWorkflowReleaseHook()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseWorkflowReleaseHook"."CaseWorkflowGuid" IS 'Guid of the Case Workflow the release hook belongs to.';
                COMMENT ON COLUMN "CaseWorkflowReleaseHook"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeEntityAnalysisModelGraphRecall()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "EntityAnalysisModelGraphRecall"."EntityAnalysisModelId" IS 'The model the graph recall belongs to, matching EntityAnalysisModel.Id.';
                COMMENT ON COLUMN "EntityAnalysisModelGraphRecall"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeEntityAnalysisModelResponseElevationRange()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "EntityAnalysisModelResponseElevationRange"."EntityAnalysisModelId" IS 'The model the range is registered against, matching EntityAnalysisModel.Id.';
                COMMENT ON COLUMN "EntityAnalysisModelResponseElevationRange"."NotificationDestination" IS 'The email address or phone number the notification is sent to.';
                COMMENT ON COLUMN "EntityAnalysisModelResponseElevationRange"."NotificationSubject" IS 'The subject of the notification, which may carry tokens replaced from the transaction.';
                COMMENT ON COLUMN "EntityAnalysisModelResponseElevationRange"."NotificationBody" IS 'The body of the notification, which may carry tokens replaced from the transaction.';
                COMMENT ON COLUMN "EntityAnalysisModelResponseElevationRange"."HttpEndpoint" IS 'The web hook address called when the response elevation falls in the range.';
                COMMENT ON COLUMN "EntityAnalysisModelResponseElevationRange"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeEntityAnalysisModelSvirfd()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "EntityAnalysisModelSvirfd"."EntityAnalysisModelId" IS 'The model the Svirfd entry belongs to, matching EntityAnalysisModel.Id.';
                COMMENT ON COLUMN "EntityAnalysisModelSvirfd"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeGraphBuildState()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphBuildState"."GraphRegistryEdgeGuid" IS 'Guid of the edge definition the build state is for, matching GraphRegistryEdge.Guid.';
                COMMENT ON COLUMN "GraphBuildState"."LastRunDate" IS 'When the edge build last ran for the definition (UTC).';
                COMMENT ON COLUMN "GraphBuildState"."LastBatchMilliseconds" IS 'How long the last batch of the edge build took, in milliseconds.';
                COMMENT ON COLUMN "GraphBuildState"."Nodes" IS 'Number of nodes the build has written for the definition since its state was last reset.';
                COMMENT ON COLUMN "GraphBuildState"."Edges" IS 'Number of edges the build has written for the definition since its state was last reset.';
                COMMENT ON COLUMN "GraphBuildState"."Events" IS 'Number of edge events the build has written for the definition since its state was last reset.';
                COMMENT ON COLUMN "GraphBuildState"."Error" IS 'The failure of the last run, when StateId is 3. Null otherwise.';
                """);
        }

        private void DescribeGraphCommunity()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphCommunity"."ComputedDate" IS 'When the community detection that produced the community ran (UTC).';
                """);
        }

        private void DescribeGraphEdge()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphEdge"."FromNodeId" IS 'The node the edge leaves, matching GraphNode.Id.';
                COMMENT ON COLUMN "GraphEdge"."ToNodeId" IS 'The node the edge arrives at, matching GraphNode.Id.';
                COMMENT ON COLUMN "GraphEdge"."FirstSeen" IS 'The earliest transaction behind the edge (UTC).';
                COMMENT ON COLUMN "GraphEdge"."LastSeen" IS 'The latest transaction behind the edge (UTC).';
                """);
        }

        private void DescribeGraphEdgeEvent()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphEdgeEvent"."GraphEdgeId" IS 'The edge the event created or reinforced, matching GraphEdge.Id.';
                """);
        }

        private void DescribeGraphExploration()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphExploration"."GraphRegistryGuid" IS 'Guid of the Graph Registry the exploration is on.';
                """);
        }

        private void DescribeGraphNodeTag()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphNodeTag"."GraphNodeId" IS 'The node the distances are measured from, matching GraphNode.Id.';
                COMMENT ON COLUMN "GraphNodeTag"."Tag" IS 'The tag name.';
                COMMENT ON COLUMN "GraphNodeTag"."Within1" IS 'Number of nodes carrying the tag within one hop.';
                COMMENT ON COLUMN "GraphNodeTag"."Within2" IS 'Number of nodes carrying the tag within two hops.';
                COMMENT ON COLUMN "GraphNodeTag"."Within3" IS 'Number of nodes carrying the tag within three hops.';
                COMMENT ON COLUMN "GraphNodeTag"."ComputedDate" IS 'When the distance cycle that wrote the row ran (UTC).';
                """);
        }

        private void DescribeGraphPattern()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphPattern"."MemberCount" IS 'Number of nodes in the instance.';
                COMMENT ON COLUMN "GraphPattern"."WindowFrom" IS 'Start of the period the instance covers (UTC).';
                COMMENT ON COLUMN "GraphPattern"."WindowTo" IS 'End of the period the instance covers (UTC).';
                COMMENT ON COLUMN "GraphPattern"."FirstDetectedDate" IS 'When a detector first found the instance (UTC).';
                COMMENT ON COLUMN "GraphPattern"."LastDetectedDate" IS 'When a detector last found the instance (UTC).';
                COMMENT ON COLUMN "GraphPattern"."DecidedUser" IS 'The user who last marked the instance seen, dismissed or cased. Null while it is new.';
                COMMENT ON COLUMN "GraphPattern"."DecidedDate" IS 'When that decision was made (UTC). Null while it is new.';
                """);
        }

        private void DescribeGraphPatternNode()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphPatternNode"."GraphPatternId" IS 'The pattern instance the member belongs to, matching GraphPattern.Id.';
                COMMENT ON COLUMN "GraphPatternNode"."GraphNodeId" IS 'The node that is the member, matching GraphNode.Id.';
                COMMENT ON COLUMN "GraphPatternNode"."Role" IS 'The part the node plays in the instance: source, intermediary, sink or member.';
                """);
        }

        private void DescribeGraphRegistry()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphRegistry"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeGraphRegistryEdge()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphRegistryEdge"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeGraphRegistryRole()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "GraphRegistryRole"."ImportId" IS 'The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.';
                """);
        }

        private void DescribeModelDriftObservation()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ModelDriftObservation"."EntityAnalysisModelId" IS 'The model whose score was checked, matching EntityAnalysisModel.Id.';
                COMMENT ON COLUMN "ModelDriftObservation"."ObservedDate" IS 'When the drift check ran (UTC).';
                """);
        }

        private void DescribeProcessBinding()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessBinding"."DefinitionKey" IS 'The BPMN process id the binding starts or asks to decide. Its latest version must be approved.';
                COMMENT ON COLUMN "ProcessBinding"."VariableMappingJson" IS 'JSON that maps values of the event to the variables the process is started with. Null passes the standard variables only.';
                COMMENT ON COLUMN "ProcessBinding"."ReEntrant" IS 'True lets the binding react to a use of the entity that was itself caused by a process step. False prevents loops.';
                COMMENT ON COLUMN "ProcessBinding"."Enabled" IS 'False switches the binding off without removing it.';
                """);
        }

        private void DescribeProcessDefinition()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessDefinition"."DefinitionKey" IS 'The BPMN process id or DMN decision id the definition is known by.';
                """);
        }

        private void DescribeProcessEmission()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessEmission"."BusinessKey" IS 'The business key of the event, such as the case id.';
                """);
        }

        private void DescribeProcessHook()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessHook"."DefinitionKey" IS 'The BPMN process id the hook starts, or for mode 2 the process expected to be waiting. Its latest version must be approved.';
                COMMENT ON COLUMN "ProcessHook"."MessageName" IS 'The message to correlate, for mode 2 only.';
                COMMENT ON COLUMN "ProcessHook"."VariableMappingJson" IS 'JSON that maps values of the event to the variables passed to the process. Null passes the standard variables only.';
                COMMENT ON COLUMN "ProcessHook"."Enabled" IS 'False pauses the hook; events that arrive meanwhile are not queued for it.';
                """);
        }

        private void DescribeProcessInstance()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessInstance"."DefinitionKey" IS 'The BPMN process id the instance runs.';
                COMMENT ON COLUMN "ProcessInstance"."DefinitionVersionId" IS 'The approved version of the definition the instance was started on, matching ProcessDefinitionVersion.Id.';
                COMMENT ON COLUMN "ProcessInstance"."EngineInstanceId" IS 'The id the process engine gave the instance. Null until the engine has confirmed the start.';
                COMMENT ON COLUMN "ProcessInstance"."BusinessKey" IS 'What the instance is about, such as a case id.';
                COMMENT ON COLUMN "ProcessInstance"."HookId" IS 'The hook that started the instance, matching ProcessHook.Id. Null for a manual start.';
                COMMENT ON COLUMN "ProcessInstance"."OutboxId" IS 'The outbox event that started the instance, matching ProcessOutbox.Id. Null for a manual start.';
                COMMENT ON COLUMN "ProcessInstance"."RunAsUser" IS 'The Jube user the service tasks of the instance run as, copied from the definition version it was started on.';
                """);
        }

        private void DescribeProcessOutbox()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessOutbox"."ScopeId" IS 'The scope of the event that hooks can be narrowed to, such as the case workflow id. Null when the event has none.';
                COMMENT ON COLUMN "ProcessOutbox"."BusinessKey" IS 'The business key of the event, such as the case id.';
                COMMENT ON COLUMN "ProcessOutbox"."Actor" IS 'The user whose action caused the event.';
                COMMENT ON COLUMN "ProcessOutbox"."CorrelationId" IS 'Identifier that ties the event to the instances and emissions that follow from it.';
                COMMENT ON COLUMN "ProcessOutbox"."VariablesJson" IS 'JSON of the values of the event offered to hooks as process variables.';
                COMMENT ON COLUMN "ProcessOutbox"."Attempts" IS 'How many times handling has been attempted.';
                COMMENT ON COLUMN "ProcessOutbox"."NextAttemptDate" IS 'When the event will next be tried (UTC).';
                COMMENT ON COLUMN "ProcessOutbox"."LockedUntilDate" IS 'Until when the starter that picked the event up holds it (UTC), after which another may take it. Null when it is not held.';
                COMMENT ON COLUMN "ProcessOutbox"."CompletedDate" IS 'When handling finished (UTC). Null until then.';
                COMMENT ON COLUMN "ProcessOutbox"."HooksMatched" IS 'How many hooks matched the event, once handled.';
                COMMENT ON COLUMN "ProcessOutbox"."HooksFired" IS 'How many of the matched hooks started or correlated a process.';
                """);
        }

        private void DescribeProcessStepLedger()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessStepLedger"."ExternalTaskId" IS 'The id the process engine gave the external task.';
                COMMENT ON COLUMN "ProcessStepLedger"."Topic" IS 'The external task topic, which names the step the worker runs.';
                COMMENT ON COLUMN "ProcessStepLedger"."ProcessInstanceId" IS 'The id the process engine gave the instance the task belongs to.';
                COMMENT ON COLUMN "ProcessStepLedger"."DefinitionKey" IS 'The BPMN process id of the instance.';
                COMMENT ON COLUMN "ProcessStepLedger"."ActivityId" IS 'The BPMN activity id of the step in the definition.';
                COMMENT ON COLUMN "ProcessStepLedger"."BusinessKey" IS 'The business key of the instance, such as the case id.';
                COMMENT ON COLUMN "ProcessStepLedger"."Attempts" IS 'How many times the task has been delivered to a worker.';
                COMMENT ON COLUMN "ProcessStepLedger"."Message" IS 'A short account of the outcome, for a person reading the ledger.';
                COMMENT ON COLUMN "ProcessStepLedger"."WorkerId" IS 'The worker that picked the task up.';
                COMMENT ON COLUMN "ProcessStepLedger"."StartedDate" IS 'When the worker began the step (UTC).';
                COMMENT ON COLUMN "ProcessStepLedger"."FinishedDate" IS 'When the step finished with an outcome (UTC). Null while it is running.';
                """);
        }

        private void DescribeProcessTaskClaim()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessTaskClaim"."EngineTaskId" IS 'The id the process engine gave the user task.';
                COMMENT ON COLUMN "ProcessTaskClaim"."ClaimedUser" IS 'The user who holds the task.';
                COMMENT ON COLUMN "ProcessTaskClaim"."ClaimedDate" IS 'When the task was claimed (UTC).';
                """);
        }

        private void DescribeProcessTaskCompletion()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessTaskCompletion"."EngineTaskId" IS 'The id the process engine gave the user task.';
                COMMENT ON COLUMN "ProcessTaskCompletion"."ProcessInstanceId" IS 'The id the process engine gave the instance the task belongs to.';
                COMMENT ON COLUMN "ProcessTaskCompletion"."CompletedUser" IS 'The user who completed the task.';
                COMMENT ON COLUMN "ProcessTaskCompletion"."StartedDate" IS 'When the completion was first attempted (UTC).';
                """);
        }

        private void DescribeSanctionExemption()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "SanctionExemption"."RequestedDate" IS 'When the exemption was asked for (UTC).';
                COMMENT ON COLUMN "SanctionExemption"."DecidedDate" IS 'When the exemption was approved or rejected (UTC). Null while it is undecided.';
                COMMENT ON COLUMN "SanctionExemption"."DecisionNote" IS 'The note recorded with the decision.';
                """);
        }

        private void DescribeSanctionRescreenHit()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "SanctionRescreenHit"."RunId" IS 'The rescreen run that found the hit, matching SanctionRescreenRun.Id.';
                COMMENT ON COLUMN "SanctionRescreenHit"."EntityAnalysisModelId" IS 'The model whose transaction screened the name, matching EntityAnalysisModel.Id.';
                COMMENT ON COLUMN "SanctionRescreenHit"."ScreenedName" IS 'The name as it was screened in the transaction.';
                COMMENT ON COLUMN "SanctionRescreenHit"."SanctionEntryId" IS 'The sanction entry the name matches, matching SanctionEntry.Id.';
                COMMENT ON COLUMN "SanctionRescreenHit"."SanctionEntrySourceId" IS 'The list the entry belongs to, matching SanctionEntrySource.Id.';
                COMMENT ON COLUMN "SanctionRescreenHit"."SanctionEntryReference" IS 'The reference of the entry on its list.';
                """);
        }

        private void DescribeSanctionRescreenRun()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "SanctionRescreenRun"."UpToImportId" IS 'The watermark of the run: sanction entries from list imports up to this one have been rescreened.';
                COMMENT ON COLUMN "SanctionRescreenRun"."StartDate" IS 'When the run began (UTC).';
                COMMENT ON COLUMN "SanctionRescreenRun"."EndDate" IS 'When the run finished (UTC). Null while it is running or when it did not finish.';
                COMMENT ON COLUMN "SanctionRescreenRun"."EntriesConsidered" IS 'Number of new or revived sanction entries the run screened against.';
                COMMENT ON COLUMN "SanctionRescreenRun"."NamesScreened" IS 'Number of distinct earlier screened names the run checked.';
                COMMENT ON COLUMN "SanctionRescreenRun"."ChecksScreened" IS 'Number of name against entry comparisons the run made.';
                COMMENT ON COLUMN "SanctionRescreenRun"."Hits" IS 'Number of hits the run recorded.';
                """);
        }

        private void DescribeProcessDefinitionVersion()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessDefinitionVersion"."ProcessDefinitionId" IS 'The definition the version belongs to, matching ProcessDefinition.Id.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."VersionNumber" IS 'The version number within the definition, starting at 1.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."Content" IS 'The BPMN or DMN document itself, as text.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."HistoryTimeToLiveDays" IS 'How many days the engine keeps the history of the instances of this version.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."CalledKeysJson" IS 'JSON array of the process ids the document calls, as reported by the guard.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."DecisionKeysJson" IS 'JSON array of the decision ids the document refers to, as reported by the guard.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."SubmittedUser" IS 'The user who submitted the version for approval.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."SubmittedDate" IS 'When the version was submitted for approval (UTC).';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."DecidedUser" IS 'The user who approved or rejected the version.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."DecidedDate" IS 'When the version was approved or rejected (UTC). Null while it is undecided.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."DecisionReason" IS 'The reason given for a rejection.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."EngineDefinitionId" IS 'The id the process engine gave the deployed definition. Null until deployed.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."DeployedDate" IS 'When the version was deployed to the engine (UTC). Null until deployed.';
                COMMENT ON COLUMN "ProcessDefinitionVersion"."RetiredDate" IS 'When the version was retired because its definition was deleted (UTC). Null for a version that has not been retired.';
                """);
        }

        private void DescribeParentOfVersionTables()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseReportVersion"."CaseReportId" IS 'The row this earlier state belongs to, matching CaseReport.Id.';
                COMMENT ON COLUMN "CaseWorkflowChecklistItemVersion"."CaseWorkflowChecklistItemId" IS 'The row this earlier state belongs to, matching CaseWorkflowChecklistItem.Id.';
                COMMENT ON COLUMN "CaseWorkflowChecklistVersion"."CaseWorkflowChecklistId" IS 'The row this earlier state belongs to, matching CaseWorkflowChecklist.Id.';
                COMMENT ON COLUMN "CaseWorkflowFormValidatorVersion"."CaseWorkflowFormValidatorId" IS 'The row this earlier state belongs to, matching CaseWorkflowFormValidator.Id.';
                COMMENT ON COLUMN "CaseWorkflowReleaseHookVersion"."CaseWorkflowReleaseHookId" IS 'The row this earlier state belongs to, matching CaseWorkflowReleaseHook.Id.';
                COMMENT ON COLUMN "EntityAnalysisModelGraphRecallVersion"."EntityAnalysisModelGraphRecallId" IS 'The row this earlier state belongs to, matching EntityAnalysisModelGraphRecall.Id.';
                COMMENT ON COLUMN "EntityAnalysisModelResponseElevationRangeVersion"."EntityAnalysisModelResponseElevationRangeId" IS 'The row this earlier state belongs to, matching EntityAnalysisModelResponseElevationRange.Id.';
                COMMENT ON COLUMN "EntityAnalysisModelSvirfdVersion"."EntityAnalysisModelSvirfdId" IS 'The row this earlier state belongs to, matching EntityAnalysisModelSvirfd.Id.';
                COMMENT ON COLUMN "GraphRegistryEdgeVersion"."GraphRegistryEdgeId" IS 'The row this earlier state belongs to, matching GraphRegistryEdge.Id.';
                COMMENT ON COLUMN "GraphRegistryVersion"."GraphRegistryId" IS 'The row this earlier state belongs to, matching GraphRegistry.Id.';
                """);
        }

        private void CorrectEnumerationCommentsOnProcessBinding()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessBinding"."EntityKindId" IS 'Enumeration (ProcessBindingEntityKind): 1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow, 5 case workflow action (the category a note is filed under), 6 model.';
                COMMENT ON COLUMN "ProcessBinding"."DecisionKindId" IS '0 for a process started when the entity is used. Otherwise the decision a process takes in place of the action: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note, as in CaseDecisionRequest.KindId, and 9 the approval of a change to a model or to its configuration. One binding per entity and decision.';
                """);
        }

        private void CorrectEnumerationCommentOnUserNotification()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "UserNotification"."KindId" IS 'Enumeration (NotificationKind) of what happened: 1 Case service level breached, 2 Sanction rescreen hits, 3 Case digest, 4 Model drift, 5 Entity risk review due, 6 Case report awaiting approval, 7 Case report decided, 8 Case report feedback, 9 Process task waiting, 10 Decision settled, 11 Process task overdue, 12 Case taken over.';
                """);
        }

        private void CorrectEnumerationCommentOnCaseSimilarityComponent()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "CaseSimilarityComponent"."KindId" IS 'Enumeration (CaseSimilarityKind), the kind of fact: 1 Rule, 2 Model, 3 Tag, 4 Entity, 5 Category, 6 Measure, 7 Feature, 8 Band.';
                """);
        }

        private void CorrectEnumerationCommentOnProcessDefinitionVersion()
        {
            Execute.Sql("""
                COMMENT ON COLUMN "ProcessDefinitionVersion"."StatusId" IS 'Enumeration (ProcessDefinitionVersionStatus): 1 draft, 2 pending approval, 3 approved and deployed, 4 rejected, 5 retired when its definition was deleted, 6 superseded by a later approved version, 7 suspended because the stored document no longer passes the deployment guard or no longer matches the hash recorded at upload. A draft or rejected version can be replaced by uploading again; an approved version is never edited.';
                """);
        }

        private void CopyColumnCommentsToVersionTables()
        {
            Execute.Sql("""
                DO $$
                DECLARE
                    v_row record;
                BEGIN
                    FOR v_row IN
                        SELECT v.relname AS version_table, a.attname AS column_name,
                               col_description(l.oid, b.attnum) AS description
                        FROM pg_class v
                                 JOIN pg_namespace n ON n.oid = v.relnamespace AND n.nspname = 'public'
                                 JOIN pg_class l ON l.relnamespace = v.relnamespace
                            AND l.relname = left(v.relname, -7)
                                 JOIN pg_attribute a ON a.attrelid = v.oid AND a.attnum > 0 AND NOT a.attisdropped
                                 JOIN pg_attribute b ON b.attrelid = l.oid AND b.attname = a.attname
                            AND NOT b.attisdropped
                        WHERE v.relname IN (
                        'AskJoobyPromptAdditionVersion',
                        'AskJoobySettingVersion',
                        'CaseReportVersion',
                        'CaseSuppressionVersion',
                        'CaseWorkflowChecklistItemVersion',
                        'CaseWorkflowChecklistVersion',
                        'CaseWorkflowFormValidatorVersion',
                        'CaseWorkflowReleaseHookVersion',
                        'EntityAnalysisModelGraphRecallVersion',
                        'EntityAnalysisModelResponseElevationRangeVersion',
                        'EntityAnalysisModelSvirfdVersion',
                        'GraphRegistryEdgeVersion',
                        'GraphRegistryVersion',
                        'ProcessDefinitionVersion')
                          AND col_description(v.oid, a.attnum) IS NULL
                          AND col_description(l.oid, b.attnum) IS NOT NULL
                    LOOP
                        EXECUTE format('COMMENT ON COLUMN %I.%I IS %L', v_row.version_table, v_row.column_name,
                            v_row.description);
                    END LOOP;
                END
                $$;
                """);
        }
    }
}
