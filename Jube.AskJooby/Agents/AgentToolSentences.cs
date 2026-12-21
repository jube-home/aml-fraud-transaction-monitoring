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

namespace Jube.AskJooby.Agents
{
    internal static class AgentToolSentences
    {
        internal static readonly Dictionary<string, (string Starting, string Finished)> byName =
            new(StringComparer.Ordinal)
            {
                ["CheckRServerHealth"] = ("Checking the R server",
                    "Checked the R server"),
                ["HandBack"] = ("Handing back to whoever asked",
                    "Handed back"),
                ["WritePlan"] = ("Updating the plan",
                    "Updated the plan"),
                ["SchemaTable"] = ("Reading a table schema",
                    "Read a table schema"),
                ["CheckTurnHealth"] = ("Checking how this turn is going",
                    "Checked how this turn is going"),
                ["EvaluateDecisionTree"] = ("Fitting a decision tree to explore",
                    "Fitted a decision tree to explore"),
                ["EvaluateRandomForest"] = ("Fitting a random forest to explore",
                    "Fitted a random forest to explore"),
                ["EvaluateBoostedTrees"] = ("Fitting boosted trees to explore",
                    "Fitted boosted trees to explore"),
                ["EvaluateNaiveBayes"] = ("Fitting a naive Bayes model to explore",
                    "Fitted a naive Bayes model to explore"),
                ["EvaluateKNearestNeighbours"] = ("Fitting a nearest neighbours model to explore",
                    "Fitted a nearest neighbours model to explore"),
                ["EvaluateSupportVectorMachine"] = ("Fitting a support vector machine to explore",
                    "Fitted a support vector machine to explore"),
                ["EvaluateNeuralNetworkClassifier"] = ("Fitting a neural network to explore",
                    "Fitted a neural network to explore"),
                ["CrossValidateLogisticRegression"] = ("Fitting a logistic regression to explore",
                    "Fitted a logistic regression to explore"),
                ["AdvancedAnalyticsTrainingDataDescribeArchive"] = ("Looking at the model's archived data",
                    "Looked at the model's archived data"),
                ["AdvancedAnalyticsTrainingDataPutFromArchive"] = ("Preparing training data from the archive",
                    "Prepared training data from the archive"),
                ["AdvancedAnalyticsTrainingDataScreen"] = ("Screening the training data",
                    "Screened the training data"),
                ["AdvancedAnalyticsTrainingDataLabelByAnomaly"] = ("Finding anomalies to use as the class",
                    "Found anomalies to use as the class"),
                ["AdvancedAnalyticsTrainingDataSplit"] = ("Splitting the training data",
                    "Split the training data"),
                ["AdvancedAnalyticsTrainingDataBalance"] = ("Balancing the classes",
                    "Balanced the classes"),
                ["AdvancedAnalyticsTrainingDataBootstrap"] = ("Bootstrapping the smaller class",
                    "Bootstrapped the smaller class"),
                ["AdvancedAnalyticsTrainingDataPut"] = ("Storing advanced analytics training data",
                    "Stored advanced analytics training data"),
                ["DefaultProvisionProcessProvision"] =
                    ("Providing the default processes", "Provided the default processes"),
                ["DefaultProvisionProcessReset"] = ("Resetting the default processes", "Reset the default processes"),
                ["DefaultProvisionProcessState"] = ("Checking the state of the default processes",
                    "Checked the state of the default processes"),
                ["DefaultProvisionRoleProvision"] = ("Providing the default security roles",
                    "Provided the default security roles"),
                ["DefaultProvisionRoleReset"] =
                    ("Resetting the default security roles", "Reset the default security roles"),
                ["DefaultProvisionRoleState"] = ("Checking the state of the default security roles",
                    "Checked the state of the default security roles"),
                ["DefaultProvisionVisualisationProvision"] =
                    ("Providing the default dashboards", "Provided the default dashboards"),
                ["DefaultProvisionVisualisationReset"] =
                    ("Resetting the default dashboards", "Reset the default dashboards"),
                ["DefaultProvisionVisualisationState"] = ("Checking the state of the default dashboards",
                    "Checked the state of the default dashboards"),
                ["FirstResponderThresholdRevert"] = ("Reverting a first responder threshold",
                    "Reverted a first responder threshold"),
                ["FirstResponderThresholdVersions"] = ("Reading the history of a first responder threshold",
                    "Read the history of a first responder threshold"),
                ["DefaultProvisionWorkingCalendarProvision"] = ("Providing the default working calendar",
                    "Provided the default working calendar"),
                ["DefaultProvisionWorkingCalendarReset"] = ("Resetting the default working calendar",
                    "Reset the default working calendar"),
                ["DefaultProvisionWorkingCalendarState"] = ("Checking the state of the default working calendar",
                    "Checked the state of the default working calendar"),
                ["CaseReportNewVersion"] = ("Starting a new case report version", "Started a new case report version"),
                ["CaseReportRequestApproval"] = ("Requesting approval of a case report",
                    "Requested approval of a case report"),
                ["CaseSupervisionBreakLock"] = ("Breaking a case lock", "Broke a case lock"),
                ["CaseSupervisionStuckLocks"] = ("Finding stuck case locks", "Found stuck case locks"),
                ["CaseSupervisionTakeOver"] = ("Taking over a case", "Took over a case"),
                ["CaseSupervisionWorkload"] = ("Fetching the case supervision workload",
                    "Fetched the case supervision workload"),
                ["CaseSuppressionRequest"] = ("Requesting a case suppression", "Requested a case suppression"),
                ["CaseTagChoices"] = ("Fetching the case tag choices", "Fetched the case tag choices"),
                ["CaseWorkflowDisplayExecutionRenderForm"] =
                    ("Rendering a case workflow form", "Rendered a case workflow form"),
                ["CaseWorkflowDisplayExecutionRenderFormEntries"] = ("Rendering case workflow form entries",
                    "Rendered case workflow form entries"),
                ["CaseWorkflowXPathFields"] = ("Fetching the case workflow XPath fields",
                    "Fetched the case workflow XPath fields"),
                ["CaseWorkflowXPathPreview"] = ("Previewing a case workflow XPath source",
                    "Previewed a case workflow XPath source"),
                ["DockerHostInfoNow"] = ("Fetching the Docker host information", "Fetched the Docker host information"),
                ["EntityAnalysisModelActivationRuleOverrideUpdateOverrideKind"] = (
                    "Updating an entity analysis model activation rule override kind",
                    "Updated an entity analysis model activation rule override kind"),
                ["EntityAnalysisModelActivationRuleProcesses"] = (
                    "Fetching the processes of an entity analysis model activation rule",
                    "Fetched the processes of an entity analysis model activation rule"),
                ["EntityAnalysisModelBacktestFields"] = ("Fetching the fields of an entity analysis model backtest",
                    "Fetched the fields of an entity analysis model backtest"),
                ["EntityAnalysisModelBacktestResult"] = ("Fetching the result of an entity analysis model backtest",
                    "Fetched the result of an entity analysis model backtest"),
                ["EntityAnalysisModelBacktestStatus"] = ("Fetching the status of an entity analysis model backtest",
                    "Fetched the status of an entity analysis model backtest"),
                ["EntityAnalysisModelBacktestTune"] = ("Tuning an entity analysis model backtest",
                    "Tuned an entity analysis model backtest"),
                ["EntityAnalysisModelDependencyDependencies"] = (
                    "Fetching what an entity analysis model entity depends on",
                    "Fetched what an entity analysis model entity depends on"),
                ["EntityAnalysisModelDependencyDependents"] = (
                    "Fetching what depends on an entity analysis model entity",
                    "Fetched what depends on an entity analysis model entity"),
                ["EntityAnalysisModelDependencyIssues"] = ("Fetching the dependency issues of an entity analysis model",
                    "Fetched the dependency issues of an entity analysis model"),
                ["EntityAnalysisModelGraphRecallFields"] = (
                    "Fetching the fields of an entity analysis model graph recall",
                    "Fetched the fields of an entity analysis model graph recall"),
                ["EntityAnalysisModelHistorySimulationAbstractionAggregation"] = (
                    "Simulating an entity analysis model abstraction aggregation over history",
                    "Simulated an entity analysis model abstraction aggregation over history"),
                ["EntityAnalysisModelHistorySimulationTtlCounterValue"] = (
                    "Simulating an entity analysis model TTL counter value over history",
                    "Simulated an entity analysis model TTL counter value over history"),
                ["EntityAnalysisModelIntegrityEngineState"] = (
                    "Fetching the engine state of the entity analysis model integrity check",
                    "Fetched the engine state of the entity analysis model integrity check"),
                ["EntityAnalysisModelIntegrityGraph"] = ("Fetching the entity analysis model integrity graph",
                    "Fetched the entity analysis model integrity graph"),
                ["EntityAnalysisModelIntegrityModels"] = ("Listing the models of the integrity check",
                    "Listed the models of the integrity check"),
                ["EntityAnalysisModelInvocationContextBlank"] = (
                    "Building a blank entity analysis model invocation context",
                    "Built a blank entity analysis model invocation context"),
                ["EntityAnalysisModelInvocationContextFromArchive"] = (
                    "Building an entity analysis model invocation context from the archive",
                    "Built an entity analysis model invocation context from the archive"),
                ["EntityAnalysisModelInvocationContextFromRequestJson"] = (
                    "Building an entity analysis model invocation context from request JSON",
                    "Built an entity analysis model invocation context from request JSON"),
                ["EntityAnalysisModelInvocationContextOverlay"] = (
                    "Overlaying an entity analysis model invocation context",
                    "Overlaid an entity analysis model invocation context"),
                ["EntityAnalysisModelSvirfdFields"] = ("Fetching the fields of an entity analysis model Svirfd",
                    "Fetched the fields of an entity analysis model Svirfd"),
                ["EntityAnalysisModelTimeWindowAbstractionRule"] = (
                    "Fetching the abstraction rule of an entity analysis model time window",
                    "Fetched the abstraction rule of an entity analysis model time window"),
                ["EntityAnalysisModelTimeWindowIntervals"] = (
                    "Fetching the intervals of an entity analysis model time window",
                    "Fetched the intervals of an entity analysis model time window"),
                ["EntityAnalysisModelTimeWindowTtlCounter"] = (
                    "Fetching the TTL counter of an entity analysis model time window",
                    "Fetched the TTL counter of an entity analysis model time window"),
                ["ErasureRequest"] = ("Requesting an erasure", "Requested an erasure"),
                ["EtcdClusterStatusNow"] = ("Fetching the etcd cluster status", "Fetched the etcd cluster status"),
                ["EtcdHashKv"] = ("Fetching the etcd KV hash", "Fetched the etcd KV hash"),
                ["EtcdMaintenanceStatus"] = ("Fetching the etcd maintenance status",
                    "Fetched the etcd maintenance status"),
                ["GraphRegistryEdgeKeys"] = ("Fetching the edge keys of a graph registry",
                    "Fetched the edge keys of a graph registry"),
                ["GraphRegistryEdgeModels"] = ("Fetching the models an edge may name",
                    "Fetched the models an edge may name"),
                ["GraphRegistryEdgeFields"] = ("Fetching the fields an edge may name",
                    "Fetched the fields an edge may name"),
                ["GraphRegistryEdgeNodes"] = ("Fetching the nodes of a graph registry",
                    "Fetched the nodes of a graph registry"),
                ["GraphRenderSvg"] = ("Rendering a graph as SVG", "Rendered a graph as SVG"),
                ["GraphTimeStripSvg"] = ("Rendering a graph time strip as SVG", "Rendered a graph time strip as SVG"),
                ["PatroniClusterStatusNow"] =
                    ("Fetching the Patroni cluster status", "Fetched the Patroni cluster status"),
                ["PreservationSnapshot"] = ("Taking a preservation snapshot", "Took a preservation snapshot"),
                ["PreservationSnapshotDiff"] = ("Comparing preservation snapshots", "Compared preservation snapshots"),
                ["PreservationSummary"] = ("Fetching the preservation summary", "Fetched the preservation summary"),
                ["ProcessOfferForCase"] = ("Fetching the processes offered for a case",
                    "Fetched the processes offered for a case"),
                ["ProcessTriggerAddHook"] = ("Adding a process trigger hook", "Added a process trigger hook"),
                ["PaymentHoldApply"] = ("Applying an approved held payment decision",
                    "Applied an approved held payment decision"),
                ["PaymentHoldApprove"] = ("Approving a held payment request", "Approved a held payment request"),
                ["PaymentHoldReject"] = ("Rejecting a held payment request", "Rejected a held payment request"),
                ["PaymentHoldRequest"] = ("Requesting a held payment decision", "Requested a held payment decision"),
                ["RespSentinelClusterStatusNow"] = ("Fetching the RESP Sentinel cluster status",
                    "Fetched the RESP Sentinel cluster status"),
                ["EntityRiskRatingProposeForCase"] = ("Proposing an entity risk rating for a case",
                    "Proposed an entity risk rating for a case"),
                ["SanctionExemptionRequest"] = ("Requesting a sanction exemption", "Requested a sanction exemption"),
                ["SvirfdStatus"] = ("Fetching the Svirfd status", "Fetched the Svirfd status"),
                ["VisualisationRegistryDatasourceChartKinds"] = (
                    "Fetching the chart kinds of a visualisation registry datasource",
                    "Fetched the chart kinds of a visualisation registry datasource"),
                ["VisualisationRegistryDatasourceCommandExecutionCard"] = (
                    "Fetching the command execution card of a visualisation registry datasource",
                    "Fetched the command execution card of a visualisation registry datasource")
            };
    }
}