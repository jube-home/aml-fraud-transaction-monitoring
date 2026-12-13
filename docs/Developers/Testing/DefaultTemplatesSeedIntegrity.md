---
layout: default
title: Default Templates Seed Integrity
nav_order: 46
parent: Testing
grand_parent: Developers
---

# Default Templates Seed Integrity

The twenty four default visualisation registries (the report library, the executive dashboards, the case workflow
dashboard and the platform and screening dashboards) are rows of the global `Default*` template tables, written by the
database migration from `Jube.Migrations/Branches/VueVapor/Seeds/DefaultVisualisationTemplates.sql`. The demonstration
tenant holds a copy of each, made by `Seeds/ProvisionDefaultVisualisations.sql` through the same SQL function that
provisions a tenant at run time. These tests read the template seed as text and run the copies against a migrated
database, so a tile that is malformed, unguarded, unordered, unbounded, dependent on a name a model's configuration
adds, or open to another tenant fails the build rather than a dashboard.

The unit tests parse the template seed and need no database: structure, keys and their Guids, parameters, series, the
shape of every statement, the names of the tables read, the permissions each dashboard needs and the wording. The
service tests run against the migrated database: the template and copy rows exist with the values of the source, every
tile executes under the tenant row security with its default parameters and with extreme parameter values, a second
tenant sees none of the first tenant's rows, and applying the provision seed again adds nothing and keeps an operator's
edit.

Payload and model names are never keyed on: a tile may read the fixed members the engine writes for every model, such as
the activation, the TTL counter, the sanction and the tag sections and the standard response and timing members, and may
aggregate generically over a collection, but it never names a rule, a counter, a tag, a payload field or an adaptation
that a model's configuration adds.

The tables of the next section are generated from the seed source by
`TheInventoryTableOnTheTestingPageIsTheOneGeneratedFromTheSource`; setting `JUBE_REGENERATE_SEED_INVENTORY=1` rewrites
the block between the markers.

## Inventory

<!-- seed-inventory:start -->

| Key | Datasource | Kind | Tables read | Template words |
|---|---|---|---|---|
| `Case.WorkflowDashboard` | **Case: Workflow Dashboard** | | | |
| `Case.WorkflowDashboard.CaseAtAGlance` | Case at a glance | template | Case, CaseWorkflow, CaseWorkflowStatus | 23 |
| `Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow` | Service levels of the workflow | template | Case, CaseEvent, CaseWorkflow | 5 |
| `Case.WorkflowDashboard.WhereTheCaseIsOnTheWorkflow` | Where the case is on the workflow | template | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt` | Time in the status and what escalates it | template | Case, CaseEvent, CaseWorkflowStatus | 5 |
| `Case.WorkflowDashboard.QueuePosition` | Queue position | template | Case | 11 |
| `Case.WorkflowDashboard.RuleThatOpenedTheCase` | Rule that opened the case | template | Case, EntityAnalysisModelActivationRule, EntityApproval | 6 |
| `Case.WorkflowDashboard.TransactionThatOpenedTheCase` | Transaction that opened the case | template | Archive, Case, EntityAnalysisModelActivationRule | 11 |
| `Case.WorkflowDashboard.WhatHappenedToTheCase` | What happened to the case | template | CaseEvent | 0 |
| `Case.WorkflowDashboard.Notes` | Notes | template | CaseNote | 0 |
| `Case.WorkflowDashboard.HistoryOfThisKey` | History of this key | column | Archive, ArchiveKey, Case | 0 |
| `Case.WorkflowDashboard.OtherCasesForThisKey` | Other cases for this key | grid | Case, CaseWorkflowStatus | 0 |
| `Case.WorkflowDashboard.NetworkSignalsForThisKey` | Network signals for this key | grid | Case, GraphNode | 0 |
| `Case.WorkflowDashboard.SuppressionsOnThisCase` | Suppressions on this case | grid | CaseSuppression | 0 |
| `Cases.AnalystActivity` | **Cases: Analyst Activity** | | | |
| `Cases.AnalystActivity.CaseActivityByTypeAndDay` | Case activity by type and day | stackedcolumn | CaseEvent | 0 |
| `Cases.AnalystActivity.PeeksAgainstFullOpens` | Peeks against full opens | column | CaseEvent | 0 |
| `Cases.AnalystActivity.ActionsByAnalyst` | Actions by analyst | heatmap | CaseEvent | 0 |
| `Cases.AnalystActivity.ClosuresByAnalystByWeek` | Closures by analyst by week | line | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Cases.AnalystActivity.NotesByAnalystAndKind` | Notes by analyst and kind | stackedbar | CaseNote | 0 |
| `Cases.AnalystActivity.NotesByAction` | Notes by action | bar | CaseNote, CaseWorkflowAction | 0 |
| `Cases.AnalystActivity.DailyClosuresAgainstTheDailyGoal` | Daily closures against the daily goal | bullet | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Cases.AnalystActivity.CurrentLocks` | Current locks | grid | Case | 0 |
| `Cases.AnalystActivity.Allocations` | Allocations | grid | CaseEvent | 0 |
| `Cases.AnalystActivity.ActivityLogForOneCase` | Activity log for one case | grid | CaseEvent | 0 |
| `Cases.FlowAndHandoffs` | **Cases: Flow and Handoffs** | | | |
| `Cases.FlowAndHandoffs.StatusToStatusTransitions` | Status to status transitions | heatmap | CaseEvent, CaseWorkflowStatus | 0 |
| `Cases.FlowAndHandoffs.CasesThatVisitedEachStatus` | Cases that visited each status | funnel | Case, CaseEvent, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Cases.FlowAndHandoffs.TimeInEachStatus` | Time in each status | boxplot | Case, CaseEvent, CaseWorkflowStatus | 0 |
| `Cases.FlowAndHandoffs.AutomaticEscalationsByStatus` | Automatic escalations by status | bar | CaseEvent, CaseWorkflowStatus | 0 |
| `Cases.FlowAndHandoffs.CaseLifetime` | Case lifetime | histogram | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Cases.FlowAndHandoffs.SuspendedAndReopenedCasesByMonth` | Suspended and reopened cases by month | stackedcolumn | CaseEvent | 0 |
| `Cases.FlowAndHandoffs.WorkflowChanges` | Workflow changes | grid | CaseEvent | 0 |
| `Cases.Registers` | **Cases: Registers** | | | |
| `Cases.Registers.OpenCasesByStatus` | Open cases by status | donut | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Cases.Registers.OpenCasesByRiskLane` | Open cases by risk lane | bar | Case | 0 |
| `Cases.Registers.RatingOfOpenCases` | Rating of open cases | column | Case | 0 |
| `Cases.Registers.CasesOpenedAndClosedByDay` | Cases opened and closed by day | combo | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Cases.Registers.CasesByOriginatingRule` | Cases by originating rule | treemap | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Cases.Registers.OpenCaseRegister` | Open case register | grid | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Cases.Registers.ClosedCaseRegister` | Closed case register | grid | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Cases.Registers.DiaryEntriesDue` | Diary entries due | grid | Case | 0 |
| `Cases.Registers.PaymentHoldsInForce` | Payment holds in force | grid | Case | 0 |
| `Cases.Registers.LegalHoldRegister` | Legal hold register | grid | Case | 0 |
| `Cases.Registers.QualitySampleRegister` | Quality sample register | grid | Case | 0 |
| `Cases.SuppressionsAndOverrides` | **Cases: Suppressions and Overrides** | | | |
| `Cases.SuppressionsAndOverrides.SuppressionRequestsByState` | Suppression requests by state | donut | CaseSuppression | 0 |
| `Cases.SuppressionsAndOverrides.SuppressionRequestsByMonth` | Suppression requests by month | stackedcolumn | CaseSuppression | 0 |
| `Cases.SuppressionsAndOverrides.HoursToDecideASuppression` | Hours to decide a suppression | histogram | CaseSuppression | 0 |
| `Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days` | Suppressions expiring in 30 days | grid | CaseSuppression | 0 |
| `Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions` | Wider impact of suppressions | grid | CaseSuppression | 0 |
| `Cases.SuppressionsAndOverrides.OverridesInForceByRuleAndEffect` | Overrides in force by rule and effect | grid | EntityAnalysisModelActivationRuleOverride | 0 |
| `Cases.SuppressionsAndOverrides.OverridesCreatedByMonth` | Overrides created by month | column | EntityAnalysisModelActivationRuleOverride | 0 |
| `Configuration.InventoryAndChangeAudit` | **Configuration: Inventory and Change Audit** | | | |
| `Configuration.InventoryAndChangeAudit.ConfigurationByModelAndKind` | Configuration by model and kind | stackedbar | EntityAnalysisModel, EntityAnalysisModelAbstractionCalculation, EntityAnalysisModelAbstractionRule, EntityAnalysisModelActivationRule, EntityAnalysisModelGatewayRule, EntityAnalysisModelInlineScript, EntityAnalysisModelRequestXpath, EntityAnalysisModelSanction, EntityAnalysisModelTag, EntityAnalysisModelTtlCounter | 0 |
| `Configuration.InventoryAndChangeAudit.ChangesByUserAndMonth` | Changes by user and month | heatmap | EntityAnalysisModelAbstractionRule, EntityAnalysisModelAbstractionRuleVersion, EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleVersion, EntityAnalysisModelGatewayRule, EntityAnalysisModelGatewayRuleVersion, EntityAnalysisModelListVersion, EntityAnalysisModelRequestXpathVersion, EntityAnalysisModelTagVersion, EntityAnalysisModelTtlCounterVersion, EntityAnalysisModelVersion | 0 |
| `Configuration.InventoryAndChangeAudit.ChangeLog` | Change log | grid | EntityAnalysisModelAbstractionRule, EntityAnalysisModelAbstractionRuleVersion, EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleVersion, EntityAnalysisModelGatewayRule, EntityAnalysisModelGatewayRuleVersion, EntityAnalysisModelListVersion, EntityAnalysisModelRequestXpathVersion, EntityAnalysisModelTagVersion, EntityAnalysisModelTtlCounterVersion, EntityAnalysisModelVersion | 0 |
| `Configuration.InventoryAndChangeAudit.ApprovalsRegister` | Approvals register | grid | EntityApproval | 0 |
| `Configuration.InventoryAndChangeAudit.AwaitingApprovalByKind` | Awaiting approval by kind | grid | EntityAnalysisModelAbstractionRule, EntityAnalysisModelActivationRule, EntityAnalysisModelGatewayRule, EntityAnalysisModelList, EntityAnalysisModelTag, EntityAnalysisModelTtlCounter, EntityApproval | 0 |
| `Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges` | Rejected and returned changes | grid | EntityApproval | 0 |
| `Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth` | Rule approval turnaround by month | boxplot | EntityAnalysisModelActivationRuleVersion, EntityApproval | 0 |
| `Configuration.InventoryAndChangeAudit.ChangesApprovedByTheirMaker` | Changes approved by their maker | grid | EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleVersion, EntityApproval | 0 |
| `Configuration.InventoryAndChangeAudit.InactiveAndLockedConfiguration` | Inactive and locked configuration | grid | EntityAnalysisModelAbstractionRule, EntityAnalysisModelActivationRule, EntityAnalysisModelGatewayRule, EntityAnalysisModelTtlCounter | 0 |
| `Configuration.InventoryAndChangeAudit.RequestFieldsAndReporting` | Request fields and reporting | grid | EntityAnalysisModelRequestXpath | 0 |
| `Configuration.InventoryAndChangeAudit.TTLCounterInventory` | TTL counter inventory | grid | EntityAnalysisModelTtlCounter | 0 |
| `Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring` | Lists and values expiring | grid | EntityAnalysisModelList, EntityAnalysisModelListValue | 0 |
| `Executive.AuditReadiness` | **Executive: Audit Readiness** | | | |
| `Executive.AuditReadiness.ReadinessChecks` | Readiness checks | template | Archive, Case, CaseEvent, CaseNote, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleVersion, EntityApproval | 0 |
| `Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem` | Alerts and the cases opened from them | grid | Archive, Case, EntityAnalysisModelActivationRule | 0 |
| `Executive.AuditReadiness.RulesAwaitingApproval` | Rules awaiting approval | grid | EntityAnalysisModelActivationRule, EntityApproval | 0 |
| `Executive.AuditReadiness.OverridesInForce` | Overrides in force | grid | EntityAnalysisModelActivationRuleOverride, EntityApproval | 0 |
| `Executive.AuditReadiness.ConfigurationChangeLog` | Configuration change log | grid | EntityAnalysisModelActivationRule, EntityApproval | 0 |
| `Executive.AuditReadiness.CaseSuppressionRequests` | Case suppression requests | grid | CaseSuppression | 0 |
| `Executive.AuditReadiness.LegalHoldsPlacedAndLifted` | Legal holds placed and lifted | grid | CaseEvent | 0 |
| `Executive.AuditReadiness.CasesSampledForQualityReviewByMonth` | Cases sampled for quality review by month | column | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.BoardComplianceOverview` | **Executive: Board Compliance Overview** | | | |
| `Executive.BoardComplianceOverview.HealthStrip` | Health strip | template | Archive, Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule, EntityApproval | 0 |
| `Executive.BoardComplianceOverview.DetectionFunnel` | Detection funnel | funnel | Archive, Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.BoardComplianceOverview.AlertsCasesAndFalsePositiveRateByMonth` | Alerts, cases and false-positive rate by month | combo | Archive, Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.BoardComplianceOverview.BacklogByMonth` | Backlog by month | combo | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.BoardComplianceOverview.OutcomeMixByMonth` | Outcome mix by month | percentstackedcolumn | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.BoardComplianceOverview.EfficiencyScorecard` | Efficiency scorecard | template | Archive, Case, CaseEvent, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.BoardComplianceOverview.LargestMovementsByRule` | Largest movements by rule | grid | Archive | 0 |
| `Executive.DetectionEffectivenessAndGeography` | **Executive: Detection Effectiveness and Geography** | | | |
| `Executive.DetectionEffectivenessAndGeography.DetectionSummary` | Detection summary | template | Archive, Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Executive.DetectionEffectivenessAndGeography.HitRateAgainstConfirmedRateByRule` | Hit rate against confirmed rate by rule | scatter | Archive, Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.DetectionEffectivenessAndGeography.AlertVolumeByRuleAndMonth` | Alert volume by rule and month | heatmap | Archive | 0 |
| `Executive.DetectionEffectivenessAndGeography.ConfirmedValueByTypologyAndMonth` | Confirmed value by typology and month | heatmap | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Executive.DetectionEffectivenessAndGeography.ResponseElevationOfAlerts` | Response elevation of alerts | histogram | Archive | 0 |
| `Executive.DetectionEffectivenessAndGeography.ShadowRulesAgainstLiveRules` | Shadow rules against live rules | grid | Archive | 0 |
| `Executive.DetectionEffectivenessAndGeography.RuleReview` | Rule review | grid | Archive, Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days` | False-positive rate by rule over 30, 90 and 365 days | grid | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Executive.RuleAndModelGovernance` | **Executive: Rule and Model Governance** | | | |
| `Executive.RuleAndModelGovernance.ScoreStability` | Score stability | template | Archive | 0 |
| `Executive.RuleAndModelGovernance.MakerCheckerIntegrity` | Maker-checker integrity | template | EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleVersion, EntityApproval | 0 |
| `Executive.RuleAndModelGovernance.GovernanceMatrix` | Governance matrix | template | EntityAnalysisModel, EntityAnalysisModelActivationRule, EntityAnalysisModelBacktestInstance, EntityApproval, ExhaustiveSearchInstance | 12 |
| `Executive.RuleAndModelGovernance.ChangesByMonthAndKind` | Changes by month and kind | stackedcolumn | EntityApproval | 0 |
| `Executive.RuleAndModelGovernance.ScoreStabilityByWeek` | Score stability by week | line | Archive | 0 |
| `Executive.RuleAndModelGovernance.RuleHitRateByWeek` | Rule hit rate by week | line | EntityAnalysisModel, EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleCounterHistory | 0 |
| `Executive.RuleAndModelGovernance.AITriageOversight` | AI triage oversight | combo | CaseEvent | 0 |
| `Executive.RuleAndModelGovernance.MachineLearningModels` | Machine-learning models | grid | ExhaustiveSearchInstance, ExhaustiveSearchInstancePromotedTrialInstance, ExhaustiveSearchInstanceTrialInstance | 0 |
| `Executive.RuleAndModelGovernance.Backtests` | Backtests | grid | EntityAnalysisModelActivationRule, EntityAnalysisModelBacktestInstance | 0 |
| `Executive.SLAAndBottlenecks` | **Executive: SLA and Bottlenecks** | | | |
| `Executive.SLAAndBottlenecks.WatchList` | Watch list | template | Case, CaseEvent, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.SLAAndBottlenecks.OpenCasesByAgeAndStatus` | Open cases by age and status | stackedbar | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.SLAAndBottlenecks.ResponseTimesAgainstTargets` | Response times against targets | bullet | Case, CaseEvent, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.SLAAndBottlenecks.TargetsMissedByMonth` | Targets missed by month | stackedcolumn | Case, CaseEvent, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.SLAAndBottlenecks.TimeInEachStatus` | Time in each status | boxplot | Case, CaseEvent, CaseWorkflowStatus | 0 |
| `Executive.SLAAndBottlenecks.QueueByAssignee` | Queue by assignee | template | Case, CaseWorkflow, CaseWorkflowStatus | 7 |
| `Executive.SLAAndBottlenecks.ClosuresByAnalystByWeek` | Closures by analyst by week | heatmap | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.SLAAndBottlenecks.AutomaticEscalationsByMonth` | Automatic escalations by month | column | CaseEvent | 0 |
| `Executive.SLAAndBottlenecks.ChecklistGatesAndSLABreachesByMonth` | Checklist gates and SLA breaches by month | stackedcolumn | CaseEvent | 0 |
| `Executive.SLAAndBottlenecks.DeadlinesFallingDue` | Deadlines falling due | grid | Case, CaseWorkflowStatus | 0 |
| `Executive.ScreeningOverview` | **Executive: Screening Overview** | | | |
| `Executive.ScreeningOverview.ScreeningSummary` | Screening summary | template | Archive, SanctionEntry, SanctionEntryImport | 0 |
| `Executive.ScreeningOverview.ListedEntriesBySource` | Listed entries by source | bar | SanctionEntry, SanctionEntrySource | 0 |
| `Executive.ScreeningOverview.SourceFreshness` | Source freshness | template | SanctionEntryImport, SanctionEntrySource | 12 |
| `Executive.ScreeningOverview.ImportResultsByMonth` | Import results by month | stackedcolumn | SanctionEntryImport | 0 |
| `Executive.ScreeningOverview.RejectedRowsByReason` | Rejected rows by reason | donut | SanctionEntryRejection | 0 |
| `Executive.ScreeningOverview.HitsByMatchDistance` | Hits by match distance | column | Archive | 0 |
| `Executive.ScreeningOverview.TransactionsScreenedAndHitsByMonth` | Transactions screened and hits by month | combo | Archive | 0 |
| `Executive.ScreeningOverview.OutcomesOfScreeningCasesByMonth` | Outcomes of screening cases by month | percentstackedbar | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Executive.ScreeningOverview.ScreeningConfiguration` | Screening configuration | grid | EntityAnalysisModelSanction | 0 |
| `Models.MachineLearning` | **Models: Machine Learning** | | | |
| `Models.MachineLearning.ExhaustiveModels` | Exhaustive models | grid | ExhaustiveSearchInstance | 0 |
| `Models.MachineLearning.PromotedModelConfusionMatrix` | Promoted model confusion matrix | heatmap | ExhaustiveSearchInstancePromotedTrialInstance | 0 |
| `Models.MachineLearning.ROCCurveOfThePromotedModel` | ROC curve of the promoted model | scatter | ExhaustiveSearchInstancePromotedTrialInstanceRoc | 0 |
| `Models.MachineLearning.VariableCorrelationWithTheOutcome` | Variable correlation with the outcome | bar | ExhaustiveSearchInstanceVariable | 0 |
| `Models.MachineLearning.ScoreOfEachTrialOverTheSearch` | Score of each trial over the search | line | ExhaustiveSearchInstanceTrialInstance | 0 |
| `Models.MachineLearning.PredictedAgainstActual` | Predicted against actual | scatter | ExhaustiveSearchInstancePromotedTrialInstancePredictedActual | 0 |
| `Models.MachineLearning.AdvancedAnalyticsTrainingRuns` | Advanced analytics training runs | grid | AdvancedAnalyticsTrainingRun | 0 |
| `Models.MachineLearning.AdvancedAnalyticsMetricsByRun` | Advanced analytics metrics by run | bar | AdvancedAnalyticsTrainingRunMetric | 0 |
| `Models.MachineLearning.AdvancedAnalyticsVariableImportance` | Advanced analytics variable importance | bar | AdvancedAnalyticsTrainingRunVariable | 0 |
| `Monitoring.Entities` | **Monitoring: Entities** | | | |
| `Monitoring.Entities.EntitiesWithTheMostAlerts` | Entities with the most alerts | grid | Archive | 0 |
| `Monitoring.Entities.EntitiesWithTheMostCases` | Entities with the most cases | grid | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Monitoring.Entities.EntitiesWithRepeatCases` | Entities with repeat cases | grid | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Monitoring.Entities.TransactionsForOneEntity` | Transactions for one entity | grid | Archive, EntityAnalysisModelActivationRule | 0 |
| `Monitoring.Entities.AlertsForOneEntityByMonth` | Alerts for one entity by month | column | Archive | 0 |
| `Monitoring.Entities.EntitiesFirstSeenByDay` | Entities first seen by day | column | Archive | 0 |
| `Monitoring.Entities.ActivationWatcherFeed` | Activation watcher feed | grid | ActivationWatcher | 0 |
| `Monitoring.Entities.ActivationWatcherMap` | Activation watcher map | map | ActivationWatcher | 0 |
| `Monitoring.TransactionVolumes` | **Monitoring: Transaction Volumes** | | | |
| `Monitoring.TransactionVolumes.TransactionsByDay` | Transactions by day | column | Archive | 0 |
| `Monitoring.TransactionVolumes.TransactionsByWeekdayAndHour` | Transactions by weekday and hour | heatmap | Archive | 0 |
| `Monitoring.TransactionVolumes.ResponseElevationByDay` | Response elevation by day | stackedcolumn | Archive | 0 |
| `Monitoring.TransactionVolumes.HighestResponseElevations` | Highest response elevations | grid | Archive, EntityAnalysisModelActivationRule | 0 |
| `Monitoring.TransactionVolumes.TagsAppliedByDay` | Tags applied by day | stackedcolumn | ArchiveTag | 0 |
| `Network.Graph` | **Network: Graph** | | | |
| `Network.Graph.CommunitiesBySizeAndConfirmedRate` | Communities by size and confirmed rate | scatter | GraphCommunity | 0 |
| `Network.Graph.CommunityLeagueTable` | Community league table | grid | GraphCommunity | 0 |
| `Network.Graph.PatternsByKindAndState` | Patterns by kind and state | stackedbar | GraphPattern | 0 |
| `Network.Graph.PatternsDetectedByWeek` | Patterns detected by week | line | GraphPattern | 0 |
| `Network.Graph.PatternRegister` | Pattern register | grid | GraphPattern | 0 |
| `Network.Graph.MostConnectedNodesByPageRank` | Most connected nodes by PageRank | grid | GraphNode | 0 |
| `Network.Graph.NodesNearConfirmedCases` | Nodes near confirmed cases | column | GraphNode | 0 |
| `Network.Graph.EdgesByKind` | Edges by kind | bar | GraphEdge | 0 |
| `Network.Graph.ComponentSizes` | Component sizes | histogram | GraphNode | 0 |
| `Platform.HealthAndPerformance` | **Platform: Health and Performance** | | | |
| `Platform.HealthAndPerformance.InvocationsByHour` | Invocations by hour | line | EntityAnalysisModel, EntityAnalysisModelProcessingCounter | 0 |
| `Platform.HealthAndPerformance.ResponseTime` | Response time | combo | EntityAnalysisModel, EntityAnalysisModelProcessingCounter | 0 |
| `Platform.HealthAndPerformance.TimeSpentByStage` | Time spent by stage | stackedbar | EntityAnalysisModel, EntityAnalysisModelStagePerformanceCounter | 0 |
| `Platform.HealthAndPerformance.AllocatedMemoryByStage` | Allocated memory by stage | bar | EntityAnalysisModel, EntityAnalysisModelResponseTimePipelineCounter | 0 |
| `Platform.HealthAndPerformance.QueueBalances` | Queue balances | line | EntityAnalysisModel, EntityAnalysisModelAsynchronousQueueBalance | 0 |
| `Platform.HealthAndPerformance.ImplicitAsynchronousTimeouts` | Implicit asynchronous timeouts | column | EntityAnalysisModel, EntityAnalysisModelProcessingCounter | 0 |
| `Platform.HealthAndPerformance.ArchiverStageTimings` | Archiver stage timings | stackedbar | ArchiverStagePerformanceCounter, EntityAnalysisModel | 0 |
| `Platform.HealthAndPerformance.ArchiverAndCaseCreationWarnings` | Archiver and case creation warnings | grid | ArchiverWarning, CaseCreationWarning, EntityAnalysisModel | 0 |
| `Platform.HealthAndPerformance.NodesAndSynchronisation` | Nodes and synchronisation | grid | EntityAnalysisModel, EntityAnalysisModelSynchronisationNodeStatusEntry | 0 |
| `Platform.HealthAndPerformance.SynchronisationSchedule` | Synchronisation schedule | grid | EntityAnalysisModel, EntityAnalysisModelSynchronisationSchedule | 0 |
| `Platform.HealthAndPerformance.ReprocessingRuns` | Reprocessing runs | grid | EntityAnalysisModel, EntityAnalysisModelReprocessingRule, EntityAnalysisModelReprocessingRuleInstance | 0 |
| `Platform.HealthAndPerformance.ExportsImportsSnapshotsAndComparisons` | Exports, imports, snapshots and comparisons | grid | EntityAnalysisModel, Export, Import, PreservationDiff, PreservationSnapshot | 0 |
| `Platform.ReportingUsage` | **Platform: Reporting Usage** | | | |
| `Platform.ReportingUsage.ReportsRunByDay` | Reports run by day | column | VisualisationRegistry, VisualisationRegistryDatasource, VisualisationRegistryDatasourceExecutionLog | 0 |
| `Platform.ReportingUsage.ReportsRunByUser` | Reports run by user | bar | VisualisationRegistry, VisualisationRegistryDatasource, VisualisationRegistryDatasourceExecutionLog | 0 |
| `Platform.ReportingUsage.FailuresByDatasource` | Failures by datasource | bar | VisualisationRegistry, VisualisationRegistryDatasource, VisualisationRegistryDatasourceExecutionLog | 0 |
| `Platform.ReportingUsage.SlowestDatasources` | Slowest datasources | grid | VisualisationRegistry, VisualisationRegistryDatasource, VisualisationRegistryDatasourceExecutionLog | 0 |
| `Platform.ReportingUsage.DatasourcesNeverRunInTheWindow` | Datasources never run in the window | grid | VisualisationRegistry, VisualisationRegistryDatasource, VisualisationRegistryDatasourceExecutionLog | 0 |
| `Rules.ActivationRulePerformance` | **Rules: Activation Rule Performance** | | | |
| `Rules.ActivationRulePerformance.ActivationsAndHitRateByDay` | Activations and hit rate by day | combo | EntityAnalysisModel, EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleCounterHistory | 0 |
| `Rules.ActivationRulePerformance.HitRateByRule` | Hit rate by rule | bar | EntityAnalysisModel, EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleCounterHistory | 0 |
| `Rules.ActivationRulePerformance.HitRateByRuleAndWeek` | Hit rate by rule and week | heatmap | EntityAnalysisModel, EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleCounterHistory | 0 |
| `Rules.ActivationRulePerformance.AlertsByRuleAndDay` | Alerts by rule and day | stackedarea | Archive | 0 |
| `Rules.ActivationRulePerformance.PrevailingRuleAgainstAllFirings` | Prevailing rule against all firings | stackedbar | Archive | 0 |
| `Rules.ActivationRulePerformance.ResponseElevationByRule` | Response elevation by rule | column | Archive | 0 |
| `Rules.ActivationRulePerformance.AlertsByWeekdayAndHour` | Alerts by weekday and hour | heatmap | Archive | 0 |
| `Rules.ActivationRulePerformance.EntitiesWithTheMostAlerts` | Entities with the most alerts | grid | Archive | 0 |
| `Rules.ActivationRulePerformance.RulesThatDidNotFire` | Rules that did not fire | grid | Archive, EntityAnalysisModelActivationRule | 0 |
| `Rules.ActivationRulePerformance.RuleLeagueTable` | Rule league table | grid | Archive, Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Rules.GatewayAndSampling` | **Rules: Gateway and Sampling** | | | |
| `Rules.GatewayAndSampling.GatewayRuleInventory` | Gateway rule inventory | grid | EntityAnalysisModelGatewayRule | 0 |
| `Rules.GatewayAndSampling.GatewayEvaluationsAndMatchesByDay` | Gateway evaluations and matches by day | combo | EntityAnalysisModel, EntityAnalysisModelGatewayRule, EntityAnalysisModelGatewayRuleCounterHistory | 0 |
| `Rules.GatewayAndSampling.SampleExecutions` | Sample executions | grid | EntityAnalysisModel, EntityAnalysisModelSampleExecutionLog | 0 |
| `Rules.OutcomesAndPrecision` | **Rules: Outcomes and Precision** | | | |
| `Rules.OutcomesAndPrecision.PrecisionByRule` | Precision by rule | bar | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OutcomesAndPrecision.CloseReasonsByRule` | Close reasons by rule | percentstackedbar | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OutcomesAndPrecision.CasesOpenedAndClosedByRule` | Cases opened and closed by rule | combo | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OutcomesAndPrecision.MedianDaysToCloseByRule` | Median days to close by rule | bar | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OutcomesAndPrecision.AnalystHoursSpentOnFalsePositivesByRule` | Analyst hours spent on false positives by rule | bar | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OutcomesAndPrecision.ConfirmedValueByRule` | Confirmed value by rule | bar | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OutcomesAndPrecision.PrecisionByMonthForOneRule` | Precision by month for one rule | line | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OutcomesAndPrecision.CumulativeGainsByResponseElevation` | Cumulative gains by response elevation | line | Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Rules.OutcomesAndPrecision.OutcomesByRule` | Outcomes by rule | grid | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Rules.OverlapAndRedundancy` | **Rules: Overlap and Redundancy** | | | |
| `Rules.OverlapAndRedundancy.RulesThatFireTogether` | Rules that fire together | heatmap | Archive | 0 |
| `Rules.OverlapAndRedundancy.AlertsOnlyThisRuleRaised` | Alerts only this rule raised | bar | Archive | 0 |
| `Rules.OverlapAndRedundancy.ShareOfEachRuleSAlertsAlsoCaughtByAnotherRule` | Share of each rule's alerts also caught by another rule | grid | Archive | 0 |
| `Rules.OverlapAndRedundancy.RulePairsRankedByOverlap` | Rule pairs ranked by overlap | grid | Archive | 0 |
| `Rules.OverlapAndRedundancy.AlertsByNumberOfRulesFired` | Alerts by number of rules fired | column | Archive | 0 |
| `Rules.ShadowAndTuningEvidence` | **Rules: Shadow and Tuning Evidence** | | | |
| `Rules.ShadowAndTuningEvidence.ShadowMatchesByDay` | Shadow matches by day | line | Archive | 0 |
| `Rules.ShadowAndTuningEvidence.ShadowRulesAgainstLiveRules` | Shadow rules against live rules | grid | Archive | 0 |
| `Rules.ShadowAndTuningEvidence.ShadowMatchesOnEntitiesLaterConfirmed` | Shadow matches on entities later confirmed | grid | Archive, Case, CaseWorkflow, CaseWorkflowStatus | 0 |
| `Rules.ShadowAndTuningEvidence.BacktestRegister` | Backtest register | grid | EntityAnalysisModelActivationRule, EntityAnalysisModelBacktestInstance | 0 |
| `Rules.ShadowAndTuningEvidence.BacktestPrecisionAndRecallForOneRule` | Backtest precision and recall for one rule | line | EntityAnalysisModelActivationRule, EntityAnalysisModelBacktestInstance | 0 |
| `Rules.ShadowAndTuningEvidence.AboveTheLineAlertOutcomesByRule` | Above the line: alert outcomes by rule | percentstackedcolumn | Case, CaseWorkflow, CaseWorkflowStatus, EntityAnalysisModelActivationRule | 0 |
| `Screening.SanctionsLists` | **Screening: Sanctions Lists** | | | |
| `Screening.SanctionsLists.ListedEntriesBySource` | Listed entries by source | bar | SanctionEntry, SanctionEntrySource | 0 |
| `Screening.SanctionsLists.EntriesAddedAndRemovedByImport` | Entries added and removed by import | combo | SanctionEntryImport | 0 |
| `Screening.SanctionsLists.ImportRuns` | Import runs | grid | SanctionEntryImport, SanctionEntrySource | 0 |
| `Screening.SanctionsLists.RejectedRowsByReason` | Rejected rows by reason | donut | SanctionEntryRejection | 0 |
| `Screening.SanctionsLists.RejectedRows` | Rejected rows | grid | SanctionEntryRejection, SanctionEntrySource | 0 |
| `Screening.SanctionsLists.StopTokens` | Stop tokens | grid | SanctionStopToken | 0 |
| `Screening.SanctionsLists.HitsByMatchDistance` | Hits by match distance | column | Archive | 0 |
| `Screening.SanctionsLists.HitsByMonth` | Hits by month | line | Archive | 0 |
| `Screening.SanctionsLists.ScreeningConfiguration` | Screening configuration | grid | EntityAnalysisModelSanction | 0 |

<!-- seed-inventory:end -->

## Test classes

### CaseWorkflowDashboardSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.CaseWorkflowDashboardSeedTests` — 2 tests. Category: Unit.

| Test                                                       | Kind | Verifies                                                               |
|------------------------------------------------------------|------|------------------------------------------------------------------------|
| `EveryTileFiltersToTheOneCaseByIdAndTakesNoOtherParameter` | Fact | Every tile filters to the one case by id and takes no other parameter. |
| `NoTileReadsTheCasePayloadAndTheTileListIsPinned`          | Fact | No tile reads the case payload and the tile list is pinned.            |

### SeededTokenNameTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededTokenNameTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                  | Kind | Verifies                                                          |
|-------------------------------------------------------|------|-------------------------------------------------------------------|
| `EverySeededNameThatIsUsedAsATokenIsStoredAsItsToken` | Fact | Every seeded name that is used as a token is stored as its token. |
| `TheScanReadsSeededRowsAndFailsWhenItReadsNone`       | Fact | The scan reads seeded rows and fails when it reads none.          |

### CasesAnalystActivitySeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.CasesAnalystActivitySeedTests` — 2 tests. Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                       |
|----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `EveryCaseEventTypeLiteralIsWithinTheDefinedRangeAndDecodesToOneLabelEverywhere` | Fact | Every case event type literal is within the defined range and decodes to one label everywhere. |
| `ClosuresByAnalystByWeekAndCurrentLocksTakeNoWindowByDesign`                     | Fact | Closures by analyst by week and current locks take no window by design.                        |

### CasesFlowAndHandoffsSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.CasesFlowAndHandoffsSeedTests` — 2 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                       |
|---------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `StatusTransitionsReadTheBeforeAndAfterOfTheStatusChangeEventsOnly` | Fact | Status transitions read the before and after of the status change events only. |
| `CaseLifetimeIsOrdered`                                             | Fact | Case lifetime is ordered.                                                      |

### CasesRegistersSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.CasesRegistersSeedTests` — 3 tests. Category: Unit.

| Test                                                       | Kind | Verifies                                                           |
|------------------------------------------------------------|------|--------------------------------------------------------------------|
| `EachRegisterOrdersByAUniqueKeyAsItsLastSortTerm`          | Fact | Each register orders by aunique key as its last sort term.         |
| `TheOpenAndClosedRegistersAreMutuallyExclusiveByPredicate` | Fact | The open and closed registers are mutually exclusive by predicate. |
| `DiaryEntriesDueIsComparedWithUtcNow`                      | Fact | Diary entries due is compared with utc now.                        |

### CasesSuppressionsSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.CasesSuppressionsSeedTests` — 2 tests. Category: Unit.

| Test                                                             | Kind | Verifies                                                                 |
|------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `SuppressionStateLiteralsAreDefinedMembersOfTheStateEnumeration` | Fact | Suppression state literals are defined members of the state enumeration. |
| `SuppressionsExpiringInThirtyDaysUseUtcNowAndAClosedInterval`    | Fact | Suppressions expiring in thirty days use utc now and aclosed interval.   |

### ConfigurationInventorySeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.ConfigurationInventorySeedTests` — 1 test. Category: Unit.

| Test                                     | Kind | Verifies                                      |
|------------------------------------------|------|-----------------------------------------------|
| `EveryApprovalKindLiteralIsADefinedKind` | Fact | Every approval kind literal is adefined kind. |

### ExecutiveSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.ExecutiveSeedTests` — 5 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                               |
|-------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `AuditReadinessEveryRowOfTheTemplateIsFedByAColumnAndNoRatioIsUnguarded`                  | Fact | Audit readiness every row of the template is fed by acolumn and no ratio is unguarded.                 |
| `BoardOverviewHealthStripRatiosAreGuardedAndTheEfficiencyScorecardUsesBothCostParameters` | Fact | Board overview health strip ratios are guarded and the efficiency scorecard uses both cost parameters. |
| `DetectionTilesTakeNoPayloadParameterAndTheFalsePositiveTileUsesThreeWindowsEndingNow`    | Fact | Detection tiles take no payload parameter and the false positive tile uses three windows ending now.   |
| `GovernanceBacktestsIsThePinnedJsonExceptionAndMakerCheckerComparesMakerWithApprover`     | Fact | Governance backtests is the pinned json exception and maker checker compares maker with approver.      |
| `SlaTargetsComeFromTheWorkflowAndANullTargetIsNeverCountedAsMissed`                       | Fact | Sla targets come from the workflow and anull target is never counted as missed.                        |

### ModelsMachineLearningSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.ModelsMachineLearningSeedTests` — 1 test. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                          |
|------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `NoUnusedWindowIsDeclaredAndPredictedAgainstActualIsOrderedAndBounded` | Fact | No unused window is declared and predicted against actual is ordered and bounded. |

### MonitoringSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.MonitoringSeedTests` — 1 test. Category: Unit.

| Test                                                         | Kind | Verifies                                                                 |
|--------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `TheEntityIsTheEntryKeyValueAndTheSurvivingTileListIsPinned` | Fact | The entity is the entry key value and the surviving tile list is pinned. |

### NetworkGraphSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.NetworkGraphSeedTests` — 1 test. Category: Unit.

| Test                                                        | Kind | Verifies                                                             |
|-------------------------------------------------------------|------|----------------------------------------------------------------------|
| `PatternKindLiteralsAreDefinedMembersAndEveryTileIsOrdered` | Fact | Pattern kind literals are defined members and every tile is ordered. |

### PlatformSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.PlatformSeedTests` — 1 test. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                               |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `FailuresAndSlowestDatasourcesExcludeLogicallyDeletedDatasourcesAndRegistries` | Fact | Failures and slowest datasources exclude logically deleted datasources and registries. |

### RulesSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.RulesSeedTests` — 3 tests. Category: Unit.

| Test                                                                | Kind | Verifies                                                                      |
|---------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `HitRateIsActivationOverEvaluationFromCounterHistoryWithANullGuard` | Fact | Hit rate is activation over evaluation from counter history with anull guard. |
| `PrecisionIsConfirmedOverClosedUsingTheWorkflowOutcomes`            | Fact | Precision is confirmed over closed using the workflow outcomes.               |
| `TheSurvivingTileListsOfTheFourRulesRegistriesArePinned`            | Fact | The surviving tile lists of the four rules registries are pinned.             |

### ScreeningSeedTests

`Jube.Test.DefaultTemplates.SeedIntegrity.Registries.ScreeningSeedTests` — 2 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                      |
|-----------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `ScreeningReadsHitsOnlyFromTheEngineSanctionSectionAndNeverFromAConfiguredSource` | Fact | Screening reads hits only from the engine sanction section and never from aconfigured source. |
| `TheListedEntriesAndRejectedRowsTilesAreTheSameSqlInBothScreeningRegistries`      | Fact | The listed entries and rejected rows tiles are the same sql in both screening registries.     |

### SeededVisualisationAccessTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationAccessTests` — 2 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                |
|----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `ThePermissionsEachDefaultDashboardNeedsArePinnedPerRegistry`              | Fact | The permissions each default dashboard needs are pinned per registry.                   |
| `EveryTableTheLibraryReadsHasATenantRowSecurityTemplateOrIsPinnedAsGlobal` | Fact | Every table the library reads has atenant row security template or is pinned as global. |

### SeededVisualisationCounterTenancyTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationCounterTenancyTests` — 3 tests. Category: Unit.

| Test                                                                                                 | Kind | Verifies                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
|------------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `EveryCounterTableADefaultTileReadsIsTiedToATenantOwnedModelOrReportSoATenantSeesOnlyItsOwnCounters` | Fact | Every counter, warning, log and run table a default tile reads (the performance counters, counter histories, warnings, execution logs, queue balances, node status, synchronisation schedule, reprocessing runs, exports, imports, snapshots and comparisons) is tied by equality joins or an EXISTS to "EntityAnalysisModel" or "VisualisationRegistry", which the visualisation runtime scopes to the caller's tenant, so a tenant sees only its own counters. |
| `TheDefaultLibraryReadsCounterTablesSoTheTenancyTestHasTeeth`                                        | Fact | The library still reads the processing counter, the activation rule counter history, the archiver warnings, the report execution log and the exports, so the tenancy test is not passing over nothing.                                                                                                                                                                                                                                                           |
| `ACounterTableReadWithoutATenantAnchorIsReportedAndOneTiedThroughARuleToTheModelIsNot`               | Fact | The check reports a bare counter read, and accepts one tied to the model through its rule or through an EXISTS on the tenant.                                                                                                                                                                                                                                                                                                                                    |

### SeededVisualisationDatabaseTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationDatabaseTests` — 8 tests. Category: Service. Collection:
Database.

| Test                                                                                                 | Kind | Verifies                                                                                                                          |
|------------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------|
| `TheMigratedDatabaseHoldsTheLibraryAndTheTestFailsWhenItDoesNot`                                     | Fact | The migrated database holds the library and the test fails when it does not.                                                      |
| `EveryRegistryParameterDatasourceSeriesAndGrantOfTheSourceExistsInTheDatabaseWithEqualValues`        | Fact | Every registry parameter datasource series and grant of the source exists in the database with equal values.                      |
| `NoLiveRowOfTheLibraryTenantLacksAParentAndEveryRoleRowHasALiveParentAndRoleAsync`                   | Fact | No live row of the library tenant lacks a parent and every role row has a live parent and role.                                   |
| `NoGuidAppearsTwiceInTheRegistryDatasourceAndParameterTablesIncludingLogicallyDeletedRowsAsync`      | Fact | No guid appears twice in the registry datasource and parameter tables including logically deleted rows.                           |
| `TheProvisionSeedRecordedItselfAsAnAppliedUnitAndAlteredNothingItDoesNotOwnAsync`                    | Fact | The provision seed recorded itself as an applied unit and altered nothing it does not own.                                        |
| `TheDemonstrationTenantHoldsTheLatchAndOneCopyOfEveryTemplateEachMarkedWithItsTemplateGuidAsync`     | Fact | The demonstration tenant holds the latch and one copy of every template each marked with its template guid.                       |
| `TheExampleWorkflowPointsAtTheLiveCaseWorkflowDashboardOfTheSameTenantWithVisualisationEnabledAsync` | Fact | The example workflow points at the live case workflow dashboard of the same tenant with visualisation enabled.                    |
| `EveryRegistryIsGrantedToTheAdministratorRoleOfTheSeedTenantResolvedAtTestTime`                      | Fact | Every registry is granted to the administrator role of the seed tenant resolved at test time; its tiles and parameters follow it. |

### SeededVisualisationDocsTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationDocsTests` — 5 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                      |
|-------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `EveryDatasourceNameInTheUserDocsTablesExistsInTheSeedSource`     | Fact | Every datasource name in the user docs tables exists in the seed source.      |
| `EveryRegistryOfTheSeedSourceHasASectionInTheUserDocs`            | Fact | Every registry of the seed source has asection in the user docs.              |
| `NoUserDocNamesADroppedOrRenamedTile`                             | Fact | No user doc names adropped or renamed tile.                                   |
| `NoUserDocQuotesAPayloadFieldParameterOrAnExampleDefault`         | Fact | No user doc quotes apayload field parameter or an example default.            |
| `TheInventoryTableOnTheTestingPageIsTheOneGeneratedFromTheSource` | Fact | The inventory table on the testing page is the one generated from the source. |

### SeededVisualisationExecutionTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationExecutionTests` — 6 tests. Category: Service. Collection:
Database.

| Test                                                                                             | Kind | Verifies                                                                                                   |
|--------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `EveryTileExecutesUnderTheTenantRowSecurityWithItsDefaultParametersAsync`                        | Fact | Every tile executes under the tenant row security with its default parameters.                             |
| `EveryTilesColumnsAreTheDeclaredSeriesNamesInOrderWhenRowsComeBackAsync`                         | Fact | Every tiles columns are the declared series names in order when rows come back.                            |
| `NoTileReturnsAnyNullInAColumnItsSeriesDeclaresAsAKeyOrALabelAsync`                              | Fact | No tile returns any null in acolumn its series declares as akey or alabel.                                 |
| `NoTileReturnsMoreRowsThanTheReportRowLimitAsync`                                                | Fact | No tile returns more rows than the report row limit.                                                       |
| `NoTileReturnsANegativeOrNotANumberCountOrRateAsync`                                             | Fact | No tile returns anegative or not anumber count or rate.                                                    |
| `EveryTileStillExecutesWhenEveryNumericParameterIsSetToItsLargestAndSmallestSensibleValuesAsync` | Fact | Every tile still executes when every numeric parameter is set to its largest and smallest sensible values. |

### SeededVisualisationIdempotenceTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationIdempotenceTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                           | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `ApplyingTheProvisionSeedAgainAddsNoRowToTheLibraryTablesOrTheProvenanceAsync` | Theory | Applying the provision seed again adds no row to the library tables or the provenance. |
| `AnOperatorEditedCommandSurvivesTheSeedBeingAppliedAgainAsync`                 | Fact   | An operator edited command survives the seed being applied again.                      |

### SeededVisualisationIsolationTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationIsolationTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                                             | Kind | Verifies                                                                                                      |
|--------------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------|
| `EveryTileExecutesForATenantThatHoldsNoDataAndListsReturnNoRowsKeyedToAnotherTenantAsync`        | Fact | Every tile executes for atenant that holds no data and lists return no rows keyed to another tenant.          |
| `TheSameTilesForTheTenantThatOwnsTheLibraryAreNotEmptyEverywhereSoTheIsolationTestHasTeethAsync` | Fact | The same tiles for the tenant that owns the library are not empty everywhere so the isolation test has teeth. |

### SeededVisualisationMappingTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationMappingTests` — 4 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                              |
|-------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AtLeastOneTileHidesAGridColumnAndOnlyTilesThatShowAGridHideOne`        | Fact | At least one tile hides a grid column and only tiles that show a grid hide one.       |
| `EveryMappedSeriesBelongsToARoleOfItsKindAndHasADataTypeTheRoleAccepts` | Fact | Every mapped series belongs to arole of its kind and has adata type the role accepts. |
| `EveryChartedTileMapsEveryRoleItsKindRequires`                          | Fact | Every charted tile maps every role its kind requires.                                 |
| `NoColumnOfATileHoldsMoreThanOneName`                                   | Fact | No column of atile holds more than one name.                                          |

### SeededVisualisationModelAgnosticTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationModelAgnosticTests` — 17 tests. Category: Unit.

| Test                                                                               | Kind | Verifies                                                                                       |
|------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `EverySeededParameterNameIsStoredAsItsToken`                                       | Fact | Every seeded parameter name is stored as its token.                                            |
| `NoCommandReadsJsonExceptThroughTheFixedEngineSections`                            | Fact | No command reads json except through the fixed engine sections.                                |
| `ThePinnedBacktestResultExceptionIsExactlyThreeTiles`                              | Fact | The pinned backtest result exception is exactly three tiles.                                   |
| `NoCommandKeysOnAConfiguredNameInsideAJsonPath`                                    | Fact | No command keys on aconfigured name inside ajson path.                                         |
| `NoTextNamesAPayloadFieldOfTheExampleModel`                                        | Fact | No text names apayload field of the example model.                                             |
| `NoParameterSelectsAPayloadFieldOrAThresholdOfAModel`                              | Fact | No parameter selects apayload field or athreshold of amodel.                                   |
| `NoCommandOrDefaultNamesARuleOfTheExampleModelOrTheDemonstration`                  | Fact | No command or default names arule of the example model or the demonstration.                   |
| `NoCommandNamesTheExampleModelItsWorkflowOrItsGuid`                                | Fact | No command names the example model its workflow or its guid.                                   |
| `NoCommandReadsADemonstrationTable`                                                | Fact | No command reads ademonstration table.                                                         |
| `RuleNameParametersDefaultToThePercentWildcardInAllThreeRegistries`                | Fact | Rule name parameters default to the percent wildcard in all three registries.                  |
| `TheEntityKeyParameterHasAPlaceholderDefaultThatMatchesNoSeededKey`                | Fact | The entity key parameter has aplaceholder default that matches no seeded key.                  |
| `TheCaseIdParameterOfTheAnalystActivityDefaultsToZero`                             | Fact | The case id parameter of the analyst activity defaults to zero.                                |
| `TheBusinessCostParametersSurviveTheRewriteAndAreUsed`                             | Fact | The business cost parameters survive the rewrite and are used.                                 |
| `EveryTableTheLibraryReadsBelongsToAClassifiedFamilyOfFixedTables`                 | Fact | Every table the library reads belongs to aclassified family of fixed tables.                   |
| `TheOverlapAndRedundancyRegistryStaysBecauseItReadsOnlyTheEngineActivationSection` | Fact | The overlap and redundancy registry stays because it reads only the engine activation section. |
| `RewrittenTilesAreRetitledAndNoTileStillClaimsAPayloadFieldOrACountry`             | Fact | Rewritten tiles are retitled and no tile still claims apayload field or acountry.              |
| `TheDroppedPayloadTilesAreGone`                                                    | Fact | The dropped payload tiles are gone.                                                            |

### SeededVisualisationParameterTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationParameterTests` — 5 tests. Category: Unit.

| Test                                                                                          | Kind | Verifies                                                                                                   |
|-----------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------|
| `EveryDeclaredParameterIsUsedByAtLeastOneDatasourceOfItsRegistry`                             | Fact | Every declared parameter is used by at least one datasource of its registry.                               |
| `EveryTokenInACommandIsADeclaredParameterOrTheContextIdOfACaseContextRegistry`                | Fact | Every token in a command is a declared parameter or the context id of a case context registry.             |
| `EveryParameterHasAKnownTypeAndADefaultThatParsesAsThatType`                                  | Fact | Every parameter has a known type and a default that parses as that type.                                   |
| `EveryRegistryDatasourceAndParameterCarriesAnEnglishDescriptionOfAtMostFiveHundredCharacters` | Fact | Every registry datasource and parameter carries an english description of at most five hundred characters. |
| `EveryRegistryThatDeclaresAFromDeclaresAToAndTheWindowIsNotInverted`                          | Fact | Every registry that declares a from declares a to and the window is not inverted.                          |

### SeededVisualisationShapeTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationShapeTests` — 17 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                        |
|-----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `RegistryNamesAreUniqueNonEmptyShortAndCarryTheGroupingPrefix`                    | Fact | Registry names are unique non empty short and carry the grouping prefix.                        |
| `DatasourceNamesAreUniqueWithinTheirRegistryAndTrimmed`                           | Fact | Datasource names are unique within their registry and trimmed.                                  |
| `ParameterNamesAreUniqueWithinTheirRegistryEvenAfterSpacesBecomeUnderscores`      | Fact | Parameter names are unique within their registry even after spaces become underscores.          |
| `DatasourcePrioritiesAreDistinctAndPositiveWithinEachRegistry`                    | Fact | Datasource priorities are distinct and positive within each registry.                           |
| `RegistryGridsAreTwelveColumnsWithPositiveSizesAndExactlyOneCaseContextRegistry`  | Fact | Registry grids are twelve columns with positive sizes and exactly one case context registry.    |
| `NoTileIsWiderThanItsGridOrHasNoHeight`                                           | Fact | No tile is wider than its grid or has no height.                                                |
| `EveryDisplayKindIsNullOrADefinedKind`                                            | Fact | Every display kind is null or a defined kind.                                                   |
| `EveryTileWithoutAChartKindDrawsAGrid`                                            | Fact | Every tile without a chart kind draws a grid.                                                   |
| `TemplateTextExistsExactlyOnTemplateKindTiles`                                    | Fact | Template text exists exactly on template kind tiles.                                            |
| `TemplateKeysAreUniqueAcrossTheLibraryFollowTheNamingRuleAndStartWithTheirParent` | Fact | Template keys are unique across the library follow the naming rule and start with their parent. |
| `EveryTemplateGuidIsTheMd5OfItsTableAndKeyWrittenAsALiteral`                      | Fact | Every template guid is the md5 of its table and key written as a literal.                       |
| `SeriesOrdinalsRunFromOneWithoutGapOrRepeat`                                      | Fact | Series ordinals run from one without gap or repeat.                                             |
| `SeriesRolesAreDefinedAndRoleOrderIsPresentExactlyWhenARoleIs`                    | Fact | Series roles are defined and role order is present exactly when a role is.                      |
| `SeriesDataTypesAreDefined`                                                       | Fact | Series data types are defined.                                                                  |
| `EveryTemplateRowIsWrittenByAdministratorAndLive`                                 | Fact | Every template row is written by administrator and live.                                        |
| `RegistrySortOrderRunsFromOneWithoutGapOrRepeat`                                  | Fact | Registry sort order runs from one without gap or repeat.                                        |
| `TheProvisionSeedIsGuardedByItsOwnSeedKeyAndByTheLatchOfTheTenant`                | Fact | The provision seed is guarded by its own seed key and by the latch of the tenant.               |

### SeededVisualisationSourceTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationSourceTests` — 2 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                               |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `TheDemonstrationSeedProvisionsTheTemplatesOnceAndNoLibrarySeedFileRemains` | Fact | The demonstration seed provisions the templates once and no library seed file remains. |
| `TheReaderSeesTheWholeLibraryAndLeavesNoStatementUnparsed`                  | Fact | The reader sees the whole library and leaves no statement unparsed.                    |

### SeededVisualisationSqlTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationSqlTests` — 11 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                               |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `EverySeriesIsTheOutputColumnOfTheOuterSelectInTheSameOrder`                | Fact | Every series is the output column of the outer select in the same order.               |
| `NoOuterSelectListContainsAStar`                                            | Fact | No outer select list contains astar.                                                   |
| `EveryCommandParsesAsASingleSelect`                                         | Fact | Every command parses as asingle select.                                                |
| `EveryTableReferencedIsRegisteredForDynamicSqlAndNeverANeverChartableTable` | Fact | Every table referenced is registered for dynamic sql and never anever chartable table. |
| `EveryCommandSurvivesTheTenantRewriteAndKeepsItsNamedParameters`            | Fact | Every command survives the tenant rewrite and keeps its named parameters.              |
| `NoCommandUsesPositionalTokensOrFunctionsTheValidatorRefuses`               | Fact | No command uses positional tokens or functions the validator refuses.                  |
| `EveryCommandThatCanReturnManyRowsHasAnOrderByInItsOuterQuery`              | Fact | Every command that can return many rows has an order by in its outer query.            |
| `EveryGridOnlyTileIsBoundedByALimitOrIsAPinnedRegister`                     | Fact | Every grid only tile is bounded by alimit or is apinned register.                      |
| `EveryClockReadIsUtcAndNoSessionZoneClockIsUsed`                            | Fact | Every clock read is utc and no session zone clock is used.                             |
| `NoCommandReadsAColumnThatCarriesFileBytesOrACredential`                    | Fact | No command reads acolumn that carries file bytes or acredential.                       |
| `NoCommandHardWiresATenantAnIdOrAGuid`                                      | Fact | No command hard wires atenant an id or aguid.                                          |

### SeededVisualisationTemplateTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationTemplateTests` — 3 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                         |
|---------------------------------------------------------|------|------------------------------------------------------------------|
| `EveryTemplateParsesInTheTemplateDialect`               | Fact | Every template parses in the template dialect.                   |
| `EveryTemplateReferencesOnlyColumnsItsCommandReturns`   | Fact | Every template references only columns its command returns.      |
| `NoTemplateCarriesAScriptAnInlineStyleOrAnEventHandler` | Fact | No template carries ascript an inline style or an event handler. |

### SeededVisualisationWordingTests

`Jube.Test.DefaultTemplates.SeedIntegrity.SeededVisualisationWordingTests` — 5 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                              |
|---------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `NamesHaveNoDoubleSpaceNoTrailingPunctuationAreShortAndStartWithACapital` | Fact | Names have no double space no trailing punctuation are short and start with acapital. |
| `NoTwoDatasourceNamesDifferOnlyInCaseOrSpacing`                           | Fact | No two datasource names differ only in case or spacing.                               |
| `EverySeriesNameFitsAPostgresIdentifierAndIsUniqueInItsDatasource`        | Fact | Every series name fits apostgres identifier and is unique in its datasource.          |
| `TheStableKeysAreUniqueAcrossTheLibrary`                                  | Fact | The stable keys are unique across the library.                                        |
| `EveryTemplateIsNonEmptyAndNoLongerThanTheTileCanSensiblyHold`            | Fact | Every template is non empty and no longer than the tile can sensibly hold.            |
