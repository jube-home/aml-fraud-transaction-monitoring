---
layout: default
title: Cases Tables
nav_order: 3
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Cases Tables

Cases, their notes, files, events, research, reports, risk assessments and suppressions, and the key journal. The Cases area of the database schema has 45 tables.

## Cases table list

- [Case](Case.md): A case raised against one archived invocation and worked by a human, identified by CaseKey and CaseKeyValue -- the search key name and the value it was raised against, and the pair every case lookup tool (CaseByCaseKeyValueGet, CaseNoteListByCaseKeyValue, CaseEventByCaseKeyValueGet, CaseFileListByCaseKeyValue and the rest) is addressed by.
- [CaseAgentReplay](CaseAgentReplay.md): A replay of the triage prompt over closed cases: for each case the model is shown only the facts that existed shortly after the case was created, with no tools, and its recommendation is compared with the outcome people actually reached.
- [CaseAgentReplayResult](CaseAgentReplayResult.md): The model's recommendation for one closed case in a replay, beside the outcome people reached.
- [CaseAgentReplayResultNote](CaseAgentReplayResultNote.md): A note written by a person auditing one result of a replay.
- [CaseAgentRun](CaseAgentRun.md): A recommendation made headlessly and read-only by the case triage agent for one open case.
- [CaseAnalystAssessment](CaseAnalystAssessment.md): An analyst's own view of how likely a case is to be confirmed, kept beside the computed likelihood.
- [CaseChecklistEvent](CaseChecklistEvent.md): Append-only audit of everything that happens to the checklist items of a case: shown, hidden, ticked, unticked, failed validation, the gate blocking or being overridden or bypassed, and SLA breach.
- [CaseChecklistItem](CaseChecklistItem.md): One checklist item as it stands on one case.
- [CaseChecklistOverride](CaseChecklistOverride.md): A supervisor's recorded grant that lets the holder of a case leave its current status, or close it, while checklist items that are shown are still not ticked.
- [CaseCreationWarning](CaseCreationWarning.md): One row per case creation stage that ran slower than its warning threshold, naming the workflow and the case key.
- [CaseDecisionRequest](CaseDecisionRequest.md): A decision on a case that an analyst asked for and that a process is driving to a final state, instead of taking effect at once: closing, moving status, reopening, releasing or refusing a held payment, submitting a form or running a macro.
- [CaseEvent](CaseEvent.md): The audit trail of a case: one row per thing that happened to it, with the before and after values where the event records a change.
- [CaseExecutionLog](CaseExecutionLog.md): One row per case search executed against the database, with the command, how long it took, how many rows came back and the error if it failed.
- [CaseFile](CaseFile.md): Files attached to a case, with the bytes in Object.
- [CaseKeyJournalPeer](CaseKeyJournalPeer.md): How the case keys of a Case Workflow compare with one another on each numeric field of the Case Key Journal, so that a key can be read against its peers as well as against its own history.
- [CaseKeyJournalPin](CaseKeyJournalPin.md): Transactions an analyst has pinned in the Case Key Journal of a Case.
- [CaseKeyJournalReplay](CaseKeyJournalReplay.md): A saved view of the case journal on a case: the window, the extra keys, the filter on the Archive, the lens and the map options.
- [CaseKeyJournalTagJob](CaseKeyJournalTagJob.md): A request to add Tags to, and remove Tags from, every transaction that matches a view of the Case Key Journal, which is more than the journal shows at once.
- [CaseKeyJournalTagJobRow](CaseKeyJournalTagJobRow.md): The Tags a transaction had before a job changed it, kept so that the job can be undone.
- [CaseLink](CaseLink.md): An analyst-made link saying two cases are related, for example two accounts of one scam.
- [CaseNote](CaseNote.md): Notes added to a case by a user, optionally carrying the action taken and the priority set at the time.
- [CaseQaReview](CaseQaReview.md): A quality review of a closed case that was picked for sampling: a second person judges how the case was handled and, when the triage agent made a recommendation, how good that recommendation was.
- [CaseReport](CaseReport.md): A regulatory report filed about a case.
- [CaseReportApproval](CaseReportApproval.md): The second person's decision on a report version: approved, or rejected with a note.
- [CaseReportFeedback](CaseReportFeedback.md): What the FIU said about a submitted report, recorded by hand: acknowledgement, rejection or a request for information.
- [CaseReportProfile](CaseReportProfile.md): How a regulatory report is built for one FIU: the template, the schema or schemas the FIU issued, and the code lists.
- [CaseReportVersion](CaseReportVersion.md): One version of a report, append only.
- [CaseResearch](CaseResearch.md): Research captured on a case: a topic, what was found, and the sources the findings rely on.
- [CaseResearchCitation](CaseResearchCitation.md): A source a research record relies on.
- [CaseRiskAssessment](CaseRiskAssessment.md): An immutable record of one computed risk assessment of a Case: how likely it is to be confirmed a true positive, how bad it would be if real, how urgent it is, and the Priority those three produce.
- [CaseSearchFilter](CaseSearchFilter.md): A search saved by one user for the Cases page: the query-builder selection and filter they composed against one Case Workflow.
- [CaseServiceLevelBreach](CaseServiceLevelBreach.md): One row per case and service level dimension that has been found in breach, so the breach is recorded and notified once however many sweeps see it.
- [CaseSimilarityComponent](CaseSimilarityComponent.md): One fact about a case used to find similar cases in the same case workflow.
- [CaseSimilarityComponentFrequency](CaseSimilarityComponentFrequency.md): How many cases of a case workflow carry each similarity component, kept in step with CaseSimilarityComponent by the similarity sweep.
- [CaseStatusTransition](CaseStatusTransition.md): One row for each stay of a case in a Case Workflow Status: when it entered the status, why, who moved it, and when and why it left, with the time spent.
- [CaseSuppression](CaseSuppression.md): A request, made from a case, to suppress or force an override key and value on models and activation rules.
- [CaseSuppressionApproval](CaseSuppressionApproval.md): One decision on one version of a request.
- [CaseSuppressionTarget](CaseSuppressionTarget.md): What a request asks to suppress or force: a whole model (RuleName null) or one activation rule on a model.
- [CaseSuppressionTransaction](CaseSuppressionTransaction.md): The evidence for a request: the archive transactions the analyst ticked as the reason for suppressing.
- [CaseSuppressionVersion](CaseSuppressionVersion.md): The earlier state of a CaseSuppression recorded each time it is updated; the live row is in CaseSuppression.
- [CaseTag](CaseTag.md): A tag applied to a case from the case manager, the case-level twin of ArchiveTag; the graph distance cycle seeds proximity-to-tag from both.
- [CaseView](CaseView.md): The last time each user looked at each Case, and what they saw: the newest case event and the risk assessment in force.
- [SessionCaseJournal](SessionCaseJournal.md): The case search a user last ran in a workflow, kept so the page can be returned to as it was left.
- [SessionCaseSearchCompiledSql](SessionCaseSearchCompiledSql.md): A case search compiled from the builder's JSON into the SQL actually executed, split into its select, where and order clauses and cached against the filter it came from.
- [SessionCaseSearchCompiledSqlExecution](SessionCaseSearchCompiledSqlExecution.md): One execution of a compiled case search, with how long it took and how many records it returned.

## Cases joins

Every declared, mapped or by name join that has a table of the Cases area at either end, child table first:

```text
"CaseAgentReplay"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAgentReplay" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseAgentReplayResult"."CaseId" = "Case"."Id" (by name, many to one, "CaseAgentReplayResult" not readable by dynamic SQL)
"CaseAgentReplayResultNote"."CaseAgentReplayResultId" = "CaseAgentReplayResult"."Id" (by name, many to one, "CaseAgentReplayResultNote" not readable by dynamic SQL, "CaseAgentReplayResult" not readable by dynamic SQL)
"CaseAgentRun"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "CaseAgentRun" not readable by dynamic SQL)
"CaseAgentRun"."CaseId" = "Case"."Id" (by name, many to one, "CaseAgentRun" not readable by dynamic SQL)
"CaseAgentRun"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAgentRun" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseAnalystAssessment"."CaseId" = "Case"."Id" (by name, many to one, "CaseAnalystAssessment" not readable by dynamic SQL)
"CaseAnalystAssessment"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAnalystAssessment" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseChecklistEvent"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistEvent" not readable by dynamic SQL)
"CaseChecklistEvent"."CaseChecklistItemId" = "CaseChecklistItem"."Id" (by name, many to zero or one, "CaseChecklistEvent" not readable by dynamic SQL, "CaseChecklistItem" not readable by dynamic SQL)
"CaseChecklistEvent"."CaseEventId" = "CaseEvent"."Id" (by name, many to zero or one, "CaseChecklistEvent" not readable by dynamic SQL)
"CaseChecklistItem"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistItem" not readable by dynamic SQL)
"CaseChecklistOverride"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistOverride" not readable by dynamic SQL)
"CaseCreationWarning"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseDecisionRequest"."CaseId" = "Case"."Id" (mapped in code, many to one, "CaseDecisionRequest" not readable by dynamic SQL)
"CaseDecisionRequest"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "CaseDecisionRequest" not readable by dynamic SQL, "ProcessInstance" not readable by dynamic SQL)
"CaseDecisionRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseDecisionRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseEvent"."CaseId" = "Case"."Id" (declared, many to zero or one)
"CaseExecutionLog"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "CaseExecutionLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseFile"."CaseId" = "Case"."Id" (declared, many to one)
"CaseFile"."CaseNoteId" = "CaseNote"."Id" (declared, many to zero or one)
"CaseFile"."CaseResearchId" = "CaseResearch"."Id" (declared, many to zero or one)
"CaseKeyJournalPin"."CaseId" = "Case"."Id" (declared, many to one, "CaseKeyJournalPin" not readable by dynamic SQL)
"CaseKeyJournalReplay"."CaseId" = "Case"."Id" (declared, many to one, "CaseKeyJournalReplay" not readable by dynamic SQL)
"CaseKeyJournalTagJobRow"."CaseKeyJournalTagJobId" = "CaseKeyJournalTagJob"."Id" (declared, many to one, "CaseKeyJournalTagJobRow" not readable by dynamic SQL, "CaseKeyJournalTagJob" not readable by dynamic SQL)
"CaseNote"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"CaseNote"."CaseId" = "Case"."Id" (declared, many to zero or one)
"CaseQaReview"."CaseId" = "Case"."Id" (by name, many to one, "CaseQaReview" not readable by dynamic SQL)
"CaseQaReview"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseQaReview" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseReport"."CaseId" = "Case"."Id" (declared, many to one, "CaseReport" not readable by dynamic SQL)
"CaseReport"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseReport" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseReportApproval"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportApproval" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
"CaseReportFeedback"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportFeedback" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
"CaseReportProfile"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseReportProfile" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"CaseReportVersion"."CaseReportId" = "CaseReport"."Id" (declared, many to one, "CaseReportVersion" not readable by dynamic SQL, "CaseReport" not readable by dynamic SQL)
"CaseResearch"."CaseId" = "Case"."Id" (declared, many to one)
"CaseResearchCitation"."CaseResearchId" = "CaseResearch"."Id" (declared, many to one)
"CaseRiskAssessment"."CaseId" = "Case"."Id" (declared, many to one, "CaseRiskAssessment" not readable by dynamic SQL)
"CaseSearchFilter"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to one, "CaseSearchFilter" not readable by dynamic SQL)
"CaseServiceLevelBreach"."CaseId" = "Case"."Id" (by name, many to one, "CaseServiceLevelBreach" not readable by dynamic SQL)
"CaseSimilarityComponent"."CaseId" = "Case"."Id" (by name, many to one, "CaseSimilarityComponent" not readable by dynamic SQL)
"CaseStatusTransition"."CaseId" = "Case"."Id" (declared, many to one, "CaseStatusTransition" not readable by dynamic SQL)
"CaseSuppression"."CaseId" = "Case"."Id" (declared, many to one)
"CaseSuppressionApproval"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
"CaseSuppressionTarget"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
"CaseSuppressionTransaction"."ArchiveId" = "Archive"."Id" (by name, many to one)
"CaseSuppressionTransaction"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
"CaseSuppressionVersion"."CaseId" = "Case"."Id" (by name, many to one)
"CaseSuppressionVersion"."CaseSuppressionId" = "CaseSuppression"."Id" (declared, many to one)
"CaseTag"."CaseId" = "Case"."Id" (by name, many to one, "CaseTag" not readable by dynamic SQL)
"CaseView"."CaseId" = "Case"."Id" (declared, many to one, "CaseView" not readable by dynamic SQL)
"CaseWorkflow"."Guid" = "Case"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflow"."Guid" = "SessionCaseJournal"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowDispatch"."CaseId" = "Case"."Id" (by name, many to zero or one, "CaseWorkflowDispatch" not readable by dynamic SQL)
"CaseWorkflowFormEntry"."CaseId" = "Case"."Id" (declared, many to zero or one)
"CaseWorkflowStatus"."Guid" = "Case"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
"GraphPattern"."CaseId" = "Case"."Id" (by name, many to zero or one)
"ProcessDecisionLog"."CaseId" = "Case"."Id" (by name, many to zero or one, "ProcessDecisionLog" not readable by dynamic SQL)
"SessionCaseSearchCompiledSqlExecution"."SessionCaseSearchCompiledSqlId" = "SessionCaseSearchCompiledSql"."Id" (by name, many to zero or one, "SessionCaseSearchCompiledSqlExecution" not readable by dynamic SQL, "SessionCaseSearchCompiledSql" not readable by dynamic SQL)
"UserNotification"."CaseId" = "Case"."Id" (by name, many to zero or one, "UserNotification" not readable by dynamic SQL)
```

The diagram of the Cases area shows its 45 tables, the 38 joins between them and the 22 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    Archive
    AskJoobyConversation
    Case
    CaseAgentReplay["CaseAgentReplay (not readable by dynamic SQL)"]
    CaseAgentReplayResult["CaseAgentReplayResult (not readable by dynamic SQL)"]
    CaseAgentReplayResultNote["CaseAgentReplayResultNote (not readable by dynamic SQL)"]
    CaseAgentRun["CaseAgentRun (not readable by dynamic SQL)"]
    CaseAnalystAssessment["CaseAnalystAssessment (not readable by dynamic SQL)"]
    CaseChecklistEvent["CaseChecklistEvent (not readable by dynamic SQL)"]
    CaseChecklistItem["CaseChecklistItem (not readable by dynamic SQL)"]
    CaseChecklistOverride["CaseChecklistOverride (not readable by dynamic SQL)"]
    CaseCreationWarning
    CaseDecisionRequest["CaseDecisionRequest (not readable by dynamic SQL)"]
    CaseEvent
    CaseExecutionLog["CaseExecutionLog (not readable by dynamic SQL)"]
    CaseFile
    CaseKeyJournalPeer["CaseKeyJournalPeer (not readable by dynamic SQL)"]
    CaseKeyJournalPin["CaseKeyJournalPin (not readable by dynamic SQL)"]
    CaseKeyJournalReplay["CaseKeyJournalReplay (not readable by dynamic SQL)"]
    CaseKeyJournalTagJob["CaseKeyJournalTagJob (not readable by dynamic SQL)"]
    CaseKeyJournalTagJobRow["CaseKeyJournalTagJobRow (not readable by dynamic SQL)"]
    CaseLink["CaseLink (not readable by dynamic SQL)"]
    CaseNote
    CaseQaReview["CaseQaReview (not readable by dynamic SQL)"]
    CaseReport["CaseReport (not readable by dynamic SQL)"]
    CaseReportApproval["CaseReportApproval (not readable by dynamic SQL)"]
    CaseReportFeedback["CaseReportFeedback (not readable by dynamic SQL)"]
    CaseReportProfile["CaseReportProfile (not readable by dynamic SQL)"]
    CaseReportVersion["CaseReportVersion (not readable by dynamic SQL)"]
    CaseResearch
    CaseResearchCitation
    CaseRiskAssessment["CaseRiskAssessment (not readable by dynamic SQL)"]
    CaseSearchFilter["CaseSearchFilter (not readable by dynamic SQL)"]
    CaseServiceLevelBreach["CaseServiceLevelBreach (not readable by dynamic SQL)"]
    CaseSimilarityComponent["CaseSimilarityComponent (not readable by dynamic SQL)"]
    CaseSimilarityComponentFrequency["CaseSimilarityComponentFrequency (not readable by dynamic SQL)"]
    CaseStatusTransition["CaseStatusTransition (not readable by dynamic SQL)"]
    CaseSuppression
    CaseSuppressionApproval
    CaseSuppressionTarget
    CaseSuppressionTransaction
    CaseSuppressionVersion
    CaseTag["CaseTag (not readable by dynamic SQL)"]
    CaseView["CaseView (not readable by dynamic SQL)"]
    CaseWorkflow
    CaseWorkflowDispatch["CaseWorkflowDispatch (not readable by dynamic SQL)"]
    CaseWorkflowFormEntry
    CaseWorkflowStatus
    GraphPattern
    ProcessDecisionLog["ProcessDecisionLog (not readable by dynamic SQL)"]
    ProcessInstance["ProcessInstance (not readable by dynamic SQL)"]
    SessionCaseJournal
    SessionCaseSearchCompiledSql["SessionCaseSearchCompiledSql (not readable by dynamic SQL)"]
    SessionCaseSearchCompiledSqlExecution["SessionCaseSearchCompiledSqlExecution (not readable by dynamic SQL)"]
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    UserNotification["UserNotification (not readable by dynamic SQL)"]
    CaseAgentReplay }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseAgentReplayResult }o..|| Case : "by name, not readable by dynamic SQL"
    CaseAgentReplayResultNote }o..|| CaseAgentReplayResult : "by name, not readable by dynamic SQL"
    CaseAgentRun }o..o| AskJoobyConversation : "by name, not readable by dynamic SQL"
    CaseAgentRun }o..|| Case : "by name, not readable by dynamic SQL"
    CaseAgentRun }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseAnalystAssessment }o..|| Case : "by name, not readable by dynamic SQL"
    CaseAnalystAssessment }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseChecklistEvent }o..|| Case : "by name, not readable by dynamic SQL"
    CaseChecklistEvent }o..o| CaseChecklistItem : "by name, not readable by dynamic SQL"
    CaseChecklistEvent }o..o| CaseEvent : "by name, not readable by dynamic SQL"
    CaseChecklistItem }o..|| Case : "by name, not readable by dynamic SQL"
    CaseChecklistOverride }o..|| Case : "by name, not readable by dynamic SQL"
    CaseCreationWarning }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseDecisionRequest }o..|| Case : "mapped in code, not readable by dynamic SQL"
    CaseDecisionRequest }o..o| ProcessInstance : "by name, not readable by dynamic SQL"
    CaseDecisionRequest }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseEvent }o--o| Case : "declared"
    CaseExecutionLog }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    CaseFile }o--|| Case : "declared"
    CaseFile }o--o| CaseNote : "declared"
    CaseFile }o--o| CaseResearch : "declared"
    CaseKeyJournalPin }o--|| Case : "declared, not readable by dynamic SQL"
    CaseKeyJournalReplay }o--|| Case : "declared, not readable by dynamic SQL"
    CaseKeyJournalTagJobRow }o--|| CaseKeyJournalTagJob : "declared, not readable by dynamic SQL"
    CaseNote }o..o| AskJoobyConversation : "by name"
    CaseNote }o--o| Case : "declared"
    CaseQaReview }o..|| Case : "by name, not readable by dynamic SQL"
    CaseQaReview }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseReport }o--|| Case : "declared, not readable by dynamic SQL"
    CaseReport }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseReportApproval }o--|| CaseReport : "declared, not readable by dynamic SQL"
    CaseReportFeedback }o--|| CaseReport : "declared, not readable by dynamic SQL"
    CaseReportProfile }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    CaseReportVersion }o--|| CaseReport : "declared, not readable by dynamic SQL"
    CaseResearch }o--|| Case : "declared"
    CaseResearchCitation }o--|| CaseResearch : "declared"
    CaseRiskAssessment }o--|| Case : "declared, not readable by dynamic SQL"
    CaseSearchFilter }o--|| CaseWorkflow : "declared, not readable by dynamic SQL"
    CaseServiceLevelBreach }o..|| Case : "by name, not readable by dynamic SQL"
    CaseSimilarityComponent }o..|| Case : "by name, not readable by dynamic SQL"
    CaseStatusTransition }o--|| Case : "declared, not readable by dynamic SQL"
    CaseSuppression }o--|| Case : "declared"
    CaseSuppressionApproval }o--|| CaseSuppression : "declared"
    CaseSuppressionTarget }o--|| CaseSuppression : "declared"
    CaseSuppressionTransaction }o..|| Archive : "by name"
    CaseSuppressionTransaction }o--|| CaseSuppression : "declared"
    CaseSuppressionVersion }o..|| Case : "by name"
    CaseSuppressionVersion }o--|| CaseSuppression : "declared"
    CaseTag }o..|| Case : "by name, not readable by dynamic SQL"
    CaseView }o--|| Case : "declared, not readable by dynamic SQL"
    CaseWorkflow }o..o{ Case : "mapped in code, direction unknown"
    CaseWorkflow }o..o{ SessionCaseJournal : "mapped in code, direction unknown"
    CaseWorkflowDispatch }o..o| Case : "by name, not readable by dynamic SQL"
    CaseWorkflowFormEntry }o--o| Case : "declared"
    CaseWorkflowStatus }o..o{ Case : "mapped in code, direction unknown"
    GraphPattern }o..o| Case : "by name"
    ProcessDecisionLog }o..o| Case : "by name, not readable by dynamic SQL"
    SessionCaseSearchCompiledSqlExecution }o..o| SessionCaseSearchCompiledSql : "by name, not readable by dynamic SQL"
    UserNotification }o..o| Case : "by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseAgentReplay", "CaseAgentReplayResult", "CaseAgentReplayResultNote", "CaseAgentRun", "CaseAnalystAssessment", "CaseChecklistEvent", "CaseChecklistItem", "CaseChecklistOverride", "CaseDecisionRequest", "CaseExecutionLog", "CaseKeyJournalPeer", "CaseKeyJournalPin", "CaseKeyJournalReplay", "CaseKeyJournalTagJob", "CaseKeyJournalTagJobRow", "CaseLink", "CaseQaReview", "CaseReport", "CaseReportApproval", "CaseReportFeedback", "CaseReportProfile", "CaseReportVersion", "CaseRiskAssessment", "CaseSearchFilter", "CaseServiceLevelBreach", "CaseSimilarityComponent", "CaseSimilarityComponentFrequency", "CaseStatusTransition", "CaseTag", "CaseView", "CaseWorkflowDispatch", "ProcessDecisionLog", "ProcessInstance", "SessionCaseSearchCompiledSql", "SessionCaseSearchCompiledSqlExecution", "TenantRegistry", "UserNotification". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
