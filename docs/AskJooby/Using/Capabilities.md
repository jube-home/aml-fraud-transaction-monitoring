---
layout: default
title: Capabilities
nav_order: 1
parent: Using Ask Jooby
grand_parent: Ask Jooby
---

# What Ask Jooby can and cannot do

This page sets out, area by area, which tasks Ask Jooby can carry out for you, which it can only partly carry out, and which it cannot. It follows from the tools the agents hold, which are listed in the [Tool Inventory](../AgentHierarchy/tool-inventory.md), and from permissions: Ask Jooby never does more than the person asking is permitted to do.

| Status | What it means | Tasks |
|--------|---------------|-------|
| can | Every step of the task has a tool. | 67 |
| partly | A tool exists but reads only, needs your confirmation or a second person's approval, is limited to the landlord, or reaches the data only through SQL. | 22 |
| cannot | No tool exists. Ask Jooby says so and names where you do it yourself. | 7 |

The status says what the tools allow, not how well a particular model uses them. A tool that changes anything stops and waits for you to approve the change, as described in [Using Ask Jooby](index.html#changes-need-your-approval).


## Cases

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Find a case by its key and say where it stands | can | `CaseByCaseKeyValueGet`, `CaseSearchRun` |  |
| List the case workflows cases can be searched in | can | `CaseSearchWorkflows` |  |
| Say which open cases need attention first and why | can | `CaseSearchRun`, `CaseSearchRiskMatrix`, `CaseSearchCounts` |  |
| Investigate a suspicious case from its journal, events and similar cases | can | `CaseKeyJournalGet`, `CaseEventByCaseKeyValueGet`, `CaseSimilarityGet`, `CaseKeyJournalTransactionGet` |  |
| Link related cases, record an analyst view of a case, or quality review a closed case | can | `CaseLinkListByCaseId`, `CaseLinkLink`, `CaseAnalystAssessmentList`, `CaseAnalystAssessmentRecord`, `CaseQaReviewList`, `CaseQaReviewSubmit`, `CaseAgentRunListByCaseId` | writes need confirmation; the triage agent's recommendations are read only because accepting one is a human act |
| Add a note and a finding to a case | can | `CaseWorkflowActionListByWorkflowGuidActiveOnly`, `CaseWorkflowPriorityList`, `CaseNoteInsert`, `CaseNoteSetFinding` | a write: the person is asked to confirm before it is made; the note is filed against an action and a priority, which are read from the case's workflow and the priority list |
| Close or escalate a case through the workflow | partly | `CaseUpdate` | CaseUpdate edits case fields; running a workflow action (close, escalate, change status) is not in the tool catalogue, so the person has to press the action |
| Start, fill, validate and submit a regulatory report on a case | can | `CaseReportProfileList`, `CaseReportListByCaseId`, `CaseReportStart`, `CaseReportSave`, `CaseReportBuildXml`, `CaseReportRequestApproval`, `CaseReportRecordSubmission`, `CaseReportRecordFeedback` | writes need confirmation; approving or rejecting a report is a human act and the filing itself happens outside the platform |
| Explain a decision held for approval, who must approve and how long it has waited | can | `CaseDecisionRequestList`, `CaseDecisionRequestGet`, `ProcessInstanceGet` |  |
| Approve a held decision request | cannot | none | approval is a human act by design, so no tool approves a decision request or a maker-checker item |
| Reassign a case or break a stuck lock | can | `CaseSupervisionStuckLocks`, `CaseSupervisionReassign`, `CaseSupervisionBreakLock` | writes need confirmation and the supervision permission |
| Close or reassign many cases, take a case over, place a legal hold or override a checklist gate | can | `CaseSupervisionGetLegalHold`, `CaseSupervisionSetLegalHold`, `CaseSupervisionTakeOver`, `CaseBulkReassign`, `CaseBulkClose`, `CaseChecklistGetHistory`, `CaseChecklistOverride` | writes need confirmation and the supervision permission; an override needs its own permission and a reason |
| Release a hold or request a suppression | partly | `CaseHoldList`, `CaseHoldRelease`, `CaseSuppressionRequest`, `CaseSuppressionCandidatesListValues` | a suppression is only requested; its approval is a human act |
| Follow a suppression request and read the evidence behind it | can | `CaseSuppressionListAwaiting`, `CaseSuppressionGet`, `CaseSuppressionGetVersions`, `CaseSuppressionCandidatesListKeys`, `CaseSuppressionCandidatesGetReasonDraft` | reads only, so no confirmation is needed; making a request is covered above, and approving, rejecting, retracting or resubmitting one is a person's act on the suppression page |
| Read, propose or import the risk rating of an entity key | can | `EntityRiskRatingGet`, `EntityRiskRatingListDue`, `EntityRiskRatingListPending`, `EntityRiskRatingSet`, `EntityRiskRatingRetract`, `EntityRiskRatingImport` | writes need confirmation; a proposed rating waits for a second person, and approving is a human act |
| Replay the triage prompt over closed cases and compare it with what people decided | can | `CaseAgentReplayStart`, `CaseAgentReplayList`, `CaseAgentReplayGet`, `CaseAgentReplayCompare`, `CaseAgentReplayListResults`, `CaseAgentReplaySetDisposition`, `CaseAgentReplayAddNote` | writes need confirmation; a replay runs in the background and is read back by its guid |
| Fix a case narrative or authorise its refresh | cannot | none | fixing a narrative version and authorising a refresh are acts only a person can perform on the case page, and the service refuses an agent |

## Case workflows and checklists

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Describe a case workflow: statuses, actions, forms, filters and roles | can | `CaseWorkflowList`, `CaseWorkflowStatusList`, `CaseWorkflowActionList`, `CaseWorkflowFormList` |  |
| Create or change a workflow action, form or macro | can | `CaseWorkflowActionCreate`, `CaseWorkflowActionUpdate`, `CaseWorkflowFormCreate`, `CaseWorkflowFormValidate` | writes need confirmation; the validate tool is the test bench |
| Show and tick a case checklist | can | `CaseChecklistGet`, `CaseChecklistCheck`, `CaseChecklistUncheck` | ticking is a write and needs confirmation |
| Show how a case workflow, one of its parts or a process definition used to read and who changed it | can | `CaseWorkflowActionListVersions`, `CaseWorkflowChecklistItemListVersions`, `CaseWorkflowChecklistListVersions`, `CaseWorkflowDisplayListVersions`, `CaseWorkflowFilterListVersions`, `CaseWorkflowFormListVersions`, `CaseWorkflowListVersions`, `CaseWorkflowMacroListVersions`, `EntityAnalysisModelReleaseHookListVersions`, `CaseWorkflowStatusListVersions`, `CaseWorkflowXPathListVersions`, `ProcessDefinitionListVersions` |  |
| List the saved versions of a case workflow with the dedicated tool | can | `CaseWorkflowListVersions` |  |

## Models and approvals

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Say which model carries the most risk and what its rules are | can | `EntityAnalysisModelList`, `EntityAnalysisModelActivationRuleList`, `EntityAnalysisModelIntegrityCheck` |  |
| Explain model change approval and where a change stands | partly | `EntityAnalysisModelResubmit`, `EntityAnalysisModelRetract` | approvals can be read through SQL on EntityApproval, and a change can be resubmitted or retracted, but approving or returning it is a human act |
| Train and compare an analytics model | partly | `SubmitDecisionTreeClassifierTraining`, `AskJoobyAnalyticsModelList`, `AskJoobyAnalyticsModelGetPromotionEvidence` | training is submitted work; promotion to a live model goes through approval |
| Read and record a model's governance statement | can | `ModelGovernanceList`, `ModelGovernanceGet`, `ModelGovernanceSet` | writes need confirmation |
| Switch an AskJooby Analytics instance on or off | can | `AskJoobyAnalyticsInstanceGet`, `AskJoobyAnalyticsInstanceAllocateToModel`, `AskJoobyAnalyticsInstanceDeallocate` | writes need confirmation and the Promote Model permission |
| Show how a model, one of its rules, lists or counters, an Exhaustive instance or an Advanced Analytics model used to read and who changed it | can | `AskJoobyAnalyticsModelListVersions`, `EntityAnalysisModelAbstractionCalculationListVersions`, `EntityAnalysisModelAbstractionRuleListVersions`, `EntityAnalysisModelActivationRuleListVersions`, `EntityAnalysisModelActivationRuleOverrideListVersions`, `EntityAnalysisModelDictionaryKvpListVersions`, `EntityAnalysisModelDictionaryListVersions`, `EntityAnalysisModelGatewayRuleListVersions`, `EntityAnalysisModelGraphRecallListVersions`, `EntityAnalysisModelHttpAdaptationListVersions`, `EntityAnalysisModelInlineFunctionListVersions`, `EntityAnalysisModelInlineScriptListVersions`, `EntityAnalysisModelListListVersions`, `EntityAnalysisModelListValueListVersions`, `EntityAnalysisModelListVersions`, `EntityAnalysisModelOverrideListVersions`, `EntityAnalysisModelRequestXPathListVersions`, `EntityAnalysisModelResponseElevationRangeListVersions`, `EntityAnalysisModelSanctionListVersions`, `EntityAnalysisModelSvirfdListVersions`, `EntityAnalysisModelTagListVersions`, `EntityAnalysisModelTtlCounterListVersions`, `ExhaustiveSearchInstanceListVersions` |  |
| Unlock a locked model so it can be edited | can | `EntityAnalysisModelUnlock`, `EntityAnalysisModelGet` | writes need confirmation; a model that is not locked is refused |
| Show how an IP intelligence entry of a model used to read | can | `EntityAnalysisModelSvirfdListVersions`, `EntityAnalysisModelSvirfdList` |  |
| Say which reprocessing rules a model has and how far each reprocessing instance has got | can | `EntityAnalysisModelReprocessingRuleList`, `EntityAnalysisModelReprocessingRuleInstanceList`, `EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingId` | starting a reprocessing needs the Trigger Reprocessing Run permission and a confirmation; on the page it is the Reprocess button of the filter |
| Show a worked example of a rule from the demonstration model | can | `EntityAnalysisModelActivationRuleFilter`, `EntityAnalysisModelGatewayRuleFilter`, `EntityAnalysisModelAbstractionRuleFilter` |  |
| Say what the engine is running for a model and read its dependency graph | can | `EntityAnalysisModelIntegrityEngineState`, `EntityAnalysisModelIntegrityGraph` |  |

## Rules and activations

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Write an activation rule and test it before saving | can | `EntityAnalysisModelActivationRuleCreate`, `EntityAnalysisModelActivationRuleValidate`, `EntityAnalysisModelSampleExecute` | writes need confirmation; a new rule goes through approval before it is live |
| Back test a rule over history and tune its threshold | partly | `EntityAnalysisModelBacktestSubmit`, `EntityAnalysisModelBacktestStatus`, `EntityAnalysisModelBacktestTune` | a back test is submitted and then waits; the answer arrives on a later turn |
| Save a tuned threshold of a rule as a new shadow rule | can | `EntityAnalysisModelActivationRuleSaveShadowVariant`, `EntityAnalysisModelActivationRuleGet` | writes need confirmation; the shadow rule goes through approval before it runs |

## Processes, tasks and bindings

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Search process instances, read open tasks and the decision log | can | `ProcessSearchList`, `ProcessSearchGetStatistics`, `ProcessTaskList`, `ProcessDecisionLogList` |  |
| List the processes available and start one on a case | can | `ProcessDefinitionList`, `ProcessInstanceStart` | starting is a write and needs confirmation; the run-as rule applies |
| Follow a running process and say what it waits for | can | `ProcessInstanceList`, `ProcessInstanceGet`, `ProcessMonitoringGetBacklog` |  |
| Say what the person's own next step is | partly | `ProcessInstanceList` | no tool lists the tasks assigned to the person; the nearest is the instance list, which shows waiting steps by instance |
| Complete or claim a task for the person | cannot | none | no tool completes or claims a task: a task is a human act |
| Author, approve or bind a process definition | partly | `ProcessDefinitionList` | process definitions and bindings are listed but not authored or approved by any tool |
| Submit, retract or retire a process definition, and edit its hooks and bindings | can | `ProcessDefinitionGetVersion`, `ProcessDefinitionSubmit`, `ProcessDefinitionRetract`, `ProcessDefinitionRetire`, `ProcessHookGet`, `ProcessHookSave`, `ProcessHookDelete`, `ProcessBindingListByEntityGuid`, `ProcessBindingSave`, `ProcessBindingDeleteById` | writes need confirmation; uploading a definition and approving or rejecting one are human acts |
| Offer processes on a workflow entity, set the working calendar, and rehearse a process | can | `ProcessOfferForCase`, `ProcessOfferReplace`, `WorkingCalendarGet`, `WorkingCalendarReplace`, `ProcessDryRunRun`, `ProcessBacktestRun`, `ProcessTriggerAddHook` | writes need confirmation |
| Say whether the process engine is healthy and what is backed up | can | `ProcessMonitoringGetEngineStatus`, `ProcessMonitoringGetBacklog`, `ProcessMonitoringListOutbox`, `ProcessMonitoringGetMetrics` |  |
| Run the platform health review agent step and hand a degraded verdict to a person | partly | `ProcessMonitoringGetEngineStatus`, `ProcessMonitoringGetBacklog` | the step is pinned to the Process Observer agent, which reads the engine status and task backlog for the tenant; database, cache, log and container health are landlord only and are not part of this review |
| Run the platform health review agent step and end the process on an OK verdict | partly | `ProcessMonitoringGetBacklog`, `ProcessMonitoringGetEngineStatus` | the step is pinned to the Process Observer agent, which reads the engine status and task backlog for the tenant; database, cache, log and container health are landlord only and are not part of this review |
| Cancel a process instance, retry an incident or requeue a dead outbox event | can | `ProcessInstanceCancel`, `ProcessInstanceRetryIncident`, `ProcessMonitoringRequeueOutbox` | writes need confirmation and the incident permission |
| Show what starts each process on a model or case workflow and which cases have a process running | can | `ProcessMapGet`, `ProcessMapGetByCaseWorkflowGuid`, `ProcessMapListCaseStates` |  |

## Sanctions

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Say which sanctions lists are loaded and how big they are | can | `RunSqlQuery` |  |
| Screen a name against the lists the way the engine does | partly | `RunSqlQuery` | there is no screening tool: SQL can match entry text but not with the engine's fuzzy matcher and stop words |
| Configure a model's sanction rule | can | `EntityAnalysisModelSanctionList`, `EntityAnalysisModelSanctionCreate` | writes need confirmation |
| Decide a sanctions hit or an exemption | cannot | none | no tool lists or decides sanction exemptions or hits |
| List, request or retract a sanction exemption | can | `SanctionExemptionList`, `SanctionExemptionRequest`, `SanctionExemptionRetract` | writes need confirmation; an exemption takes effect only when a second person approves it, which is a human act |

## Visualisation and reports

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Build a chart from the data | can | `RunSqlQuery`, `RenderChart` |  |
| List the visualisations and their data sources | can | `VisualisationRegistryList`, `VisualisationRegistryDatasourceList` |  |
| Create a visualisation and its datasource | can | `VisualisationRegistryCreate`, `VisualisationRegistryDatasourceCreate`, `VisualisationRegistryDatasourceValidate` | writes need confirmation |
| Run or schedule a library report | cannot | none | the report library and report scheduling have no tool |
| Check the SQL of a datasource without running or saving it | can | `VisualisationRegistryDatasourceCheckSql`, `VisualisationRegistryDatasourceIntrospect` |  |
| Show how a visualisation, datasource or parameter used to read and who changed it | can | `VisualisationRegistryDatasourceListVersions`, `VisualisationRegistryListVersions`, `VisualisationRegistryParameterListVersions` |  |

## Graph

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Show the network around an account | can | `GraphNeighbourhoodGet`, `GraphRenderSvg`, `GraphNodeGet` |  |
| Find the paths and money flow between two nodes | can | `GraphPathsGet`, `GraphFlowGet`, `GraphEdgeTransactionsGet` |  |
| Decide a detected pattern or override a hub | can | `GraphPatternList`, `GraphPatternDecide`, `GraphHubOverride` | writes need confirmation |
| Create or change a graph registry and its edges | can | `GraphRegistryCreate`, `GraphRegistryEdgeCreate` | writes need confirmation |
| List and decide candidate entity matches on the graph | can | `GraphEntityMatchList`, `GraphEntityMatchListByNodeId`, `GraphEntityMatchDecide` | writes need confirmation and the graph decision permission |

## Watcher

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Replay what the activation watcher saw | can | `ActivationWatcherReplay` |  |
| Replay a case's journal around a moment | can | `CaseKeyJournalAroundGet`, `CaseKeyJournalReplaySave` |  |

## Administration and permissions

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Say who can do what: roles, permissions and users | can | `RoleRegistryList`, `PermissionSpecificationList`, `UserRegistryList` |  |
| Create a role and grant it permissions | can | `RoleRegistryCreate`, `RoleRegistryPermissionCreate` | writes need confirmation; a person cannot grant a permission they do not hold |
| Create a user, reset access or revoke an API key | can | `UserRegistryCreate`, `UserRegistryApiKeyDelete` | writes need confirmation |
| Show how a user, role, role permission or tenant used to read and who changed it | partly | `RoleRegistryListVersions`, `RoleRegistryPermissionListVersions`, `TenantRegistryListVersions`, `UserRegistryListVersions` | landlord only |
| Say who holds the Process Reviewer role and what that role may do | can | `RoleRegistryList`, `UserRegistryListByRoleRegistryGuid`, `RoleRegistryPermissionList` |  |
| Reset a user's two-factor sign-in so they can enrol a new device | cannot | none | resetting a two-factor enrolment issues a credential and is an act only a person can perform on the Users page, so Ask Jooby points to it |

## Settings

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Read the Ask Jooby settings and their history | partly | `SearchRag` | the settings tables are not on the SQL allow list and no tool reads them |
| Change an Ask Jooby or platform setting | cannot | none | no tool changes a setting, by design: a change is made on the settings page and recorded in the history |

## Preservation, retention and erasure

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Show preservation snapshots and what changed between them | partly | `RunSqlQuery` | readable through SQL on the snapshot and diff tables only |
| Explain, preview or request erasure | can | `ErasureList`, `ErasurePreview`, `ErasureRequest`, `ErasureRetract`, `SearchRag` | writes need confirmation; an erasure runs only after a second person approves it, which is a human act, and conversations are retained for regulatory compliance and are not erased |
| Say what an export of the tenant configuration would carry and how big it is | partly | `PreservationSummary` | exporting and importing take a password or a file and are done on the Preservation page |

## Observability

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Say how the engine and queues are performing | partly | `EntityAnalysisModelAsynchronousQueueBalanceList`, `EntityAnalysisModelStagePerformanceCounterList` | landlord only |
| Read Postgres, cache and container health | partly | `PostgresActivityList`, `RespMetricList`, `ApplicationLogEntryList` | infrastructure tools are landlord only: other tenants cannot read them |
| Inspect and clear the dead rows of the inbound queue | can | `InboundQueueAdminGetDepth`, `InboundQueueAdminListDead`, `InboundQueueAdminRequeue`, `InboundQueueAdminDelete` | writes need confirmation; discarding a dead row is permanent |
| Say which background jobs are slow, failing or backed up | partly | `BackgroundJobPerformanceCounterList`, `BackgroundQueuePerformanceCounterList` | background job and queue counters are landlord only: other tenants cannot read them |
| Say which application servers the load balancer sees as up and whether each can be reached | partly | `HAProxyServerStatusList`, `HAProxyReachabilityProbeList` | landlord only |

## Ask Jooby itself

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Review how a run went: grade, effort and stop reason | can | `CheckTurnHealth`, `RunSqlQuery` |  |
| Explain how to tune a run that wanders | can | `SearchRag`, `RunSqlQuery` |  |
| Find an earlier conversation and what was decided | can | `AskJoobyConversationList`, `AskJoobyConversationGetMessages` |  |
| Answer a how-do-I question from the documentation | partly | `SearchRag` | chunks that have no vector yet are found by their text only, until the corpus is embedded at build time and committed |
| Research a company on the web | partly | `SearchWeb` | available only when web search or OpenCorporates is enabled |
| Check whether a candidate model can run Ask Jooby and what to change if it cannot | partly | `AskJoobyModelProfileList`, `AskJoobyModelProfileGetByGuid`, `AskJoobyBenchmarkInstanceStart`, `AskJoobyBenchmarkInstanceGet`, `AskJoobyBenchmarkInstanceListProbeResults`, `AskJoobyBenchmarkInstanceSummary` | landlord only; the prompts of a check leave the platform for the endpoint of the profile and spend tokens, so starting one needs confirmation; the key of a profile is set on the page and is never seen by an agent |
| Read the results of a model benchmark and compare models by role and memory tier | partly | `AskJoobyBenchmarkInstanceList`, `AskJoobyBenchmarkInstanceSummary`, `AskJoobyBenchmarkInstanceCompare`, `AskJoobyBenchmarkInstanceListAskResults` | landlord only; asks lost to provider errors are reported apart and are not counted as failures |

## Exact calculation

| Task | Status | Tools | Why not fully |
|------|--------|-------|---------------|
| Say how far deposits sit below a threshold | can | `IsJustBelowThreshold`, `PercentBelowThreshold` |  |
| Work out the speed implied by two uses of one card | can | `ImpliedTravelSpeed`, `DistanceBetweenPoints` |  |
| Check the identifiers on a payment instruction | can | `ValidateIban`, `ValidateBic` |  |
| Score how alike two spellings of a name are | can | `CompareNames` |  |
| Count a filing deadline from a detection date | can | `CurrentUtcTime`, `AddToDate`, `AddBusinessDays` |  |
| Say whether a UTC time fell in a customer's business hours | can | `ConvertUtcToTimeZone`, `IsWithinBusinessHours` |  |

## What stays with a person

Approving a change, deciding a sanctions hit or exemption, completing a process task, running an erasure and issuing a two-factor enrolment code are acts of a person by design. Ask Jooby reads and prepares around them, and names the page where you act.
