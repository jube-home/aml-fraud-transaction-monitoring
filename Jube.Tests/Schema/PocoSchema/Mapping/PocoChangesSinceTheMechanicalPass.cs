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

using System;
using System.Collections.Generic;

namespace Jube.Test.Schema.PocoSchema.Mapping
{
    public static class PocoChangesSinceTheMechanicalPass
    {
        private const string PrimaryKeyReason =
            "slice S3 declared the primary key the database has, so the statement that updates by key exists where it used to throw";

        private const string KeptColumnReason =
            "no migration drops a column, so the class maps the columns the platform no longer writes, skipped on insert and update";

        private const string RemovedColumnReason =
            "the columns the platform no longer wrote were never released, so the class and the migration no longer carry them";

        private const string DurationPairReason =
            "the duration slice added the unit and value columns, written by the application, beside the kept column";

        private const string MonitoringThresholdReason =
            "the monitoring threshold moved onto the model that produces the score, written by the application";

        private const string DefaultTemplateGuidReason =
            "the default templates slice added DefaultTemplateGuid, which the provisioning writes from the template and the repository carries across every update and into every version row";

        private const string TemplateDialectReason =
            "the version 1 template slice added TemplateDialectId, which the upgrade sets on markup written for version 1 and the application keeps on every save and version row";

        private const string GridHiddenReason =
            "the In grid switch added GridHidden, written by the application when the datasource is saved and copied from the template by the provisioning";

        public static readonly IReadOnlySet<string> RemovedClasses = new HashSet<string>(StringComparer.Ordinal)
        {
            "EntityAnalysisModelSuppression", "EntityAnalysisModelSuppressionVersion",
            "EntityAnalysisModelActivationRuleSuppression", "EntityAnalysisModelActivationRuleSuppressionVersion",
            "CaseWorkflowReleaseHook", "CaseWorkflowReleaseHookVersion", "CaseKeyJournalKeyIndex", "CaseNoteCitation",
            "VisualisationRegistryDatasourceRole", "VisualisationRegistryParameterRole"
        };

        public static readonly IReadOnlyDictionary<string, string> AddedClasses =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["AskJoobyModelProfile"] =
                    "the Model Benchmark slice added the candidate model profile, edited by the landlord",
                ["AskJoobyBenchmarkInstance"] =
                    "the Model Benchmark slice added the queued compatibility check or benchmark run of a profile",
                ["AskJoobyBenchmarkProbeResult"] =
                    "the Model Benchmark slice added one row per compatibility probe of a run",
                ["AskJoobyBenchmarkLoadResult"] =
                    "the load sweep added one row per concurrency level of a run",
                ["AskJoobyBenchmarkAskResult"] =
                    "the Model Benchmark slice added one row per golden ask and repeat of a benchmark run",
                ["FirstResponderThreshold"] =
                    "the First Responder thresholds slice added the override of each check, edited by the landlord",
                ["FirstResponderThresholdVersion"] =
                    "the First Responder thresholds slice added the history of each override, one row per change"
            };

        public static readonly IReadOnlyDictionary<string, string> Classes =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["FirstResponderInstance"] =
                    "the First Responder thresholds slice added ThresholdHash, written by the job once a run has read the overrides in force, and the cancel slice added CancelRequested",
                ["EntityAnalysisModel"] =
                    "slice S3 removed the two associations to the deleted legacy suppression classes and re-keyed three associations to EntityAnalysisModelGuid",
                ["ExhaustiveSearchInstanceTrialInstanceVariable"] =
                    "slice S3 re-keyed two associations to the real foreign key column ExhaustiveSearchInstanceTrialInstanceVariableId",
                ["ExhaustiveSearchInstanceVariable"] =
                    "slice S3 removed the [Association] from two properties that carry preserved data and name no direct foreign key",
                ["PermissionSpecification"] =
                    "slice S3 removed [Identity] because the column is not an identity column",
                ["GraphEdgeEvent"] =
                    "slice S3 renumbered the composite primary key positions from 2 and 1 to 1 and 0, keeping their order",
                ["Archive"] =
                    "the response elevation outcome slice added ResponseElevationOutcomeId, a column the engine writes on insert and reprocessing never updates, and the durable queue slice added BatchedDate, written by the bulk insert",
                ["ArchiveVersion"] =
                    "slice S3 added LastRewrittenDate, and the response elevation outcome slice added ResponseElevationOutcomeId, and the durable queue slice added BatchedDate, all copied from Archive when a record is versioned",
                ["AskJoobyCompaction"] =
                    "slice S3 mapped the Embedding vector column, skipped on insert, update and entity fetch",
                ["AskJoobyMemory"] =
                    "slice S3 mapped the Embedding vector column, skipped on insert, update and entity fetch",
                ["AskJoobyMessage"] =
                    "slice S3 mapped the Embedding vector column, skipped on insert, update and entity fetch",
                ["AskJoobyRagChunk"] =
                    "slice S3 mapped the Embedding vector column, skipped on insert, update and entity fetch",
                ["RagHash"] =
                    "the compact corpus slice renamed DirectoryCount and DirectoriesRead to FileCount and FilesRead when the corpus became one file per source, and dropped the embedding counts and EngineFailureId when embedding moved into the build",
                ["ArchiveEntityAnalysisModelAbstractionEntry"] = PrimaryKeyReason,
                ["CachePayloadLatestRemovalBatch"] = PrimaryKeyReason,
                ["CachePayloadLatestRemovalBatchEntry"] = PrimaryKeyReason,
                ["CachePayloadLatestRemovalBatchResponseTime"] = PrimaryKeyReason,
                ["CachePayloadRemovalBatch"] = PrimaryKeyReason,
                ["CachePayloadRemovalBatchEntry"] = PrimaryKeyReason,
                ["CachePayloadRemovalBatchResponseTime"] = PrimaryKeyReason,
                ["CacheTtlCounterEntryRemovalBatch"] = PrimaryKeyReason,
                ["CacheTtlCounterEntryRemovalBatchEntry"] = PrimaryKeyReason,
                ["CacheTtlCounterEntryRemovalBatchResponseTime"] = PrimaryKeyReason,
                ["HashCacheAssemblyInstance"] = PrimaryKeyReason,
                ["HashCacheAssemblyInstanceEntry"] = PrimaryKeyReason,
                ["HashCacheAssemblyInstanceJournal"] = PrimaryKeyReason,
                ["LocalCacheInstance"] = PrimaryKeyReason,
                ["LocalCacheInstanceKey"] = PrimaryKeyReason,
                ["LocalCacheInstanceLru"] = PrimaryKeyReason,
                ["ExhaustiveInstanceDatasetUpload"] = "the dataset upload slice added the logical deletion columns",
                ["ExhaustiveInstanceDatasetUploadFile"] = "the dataset upload slice added the logical deletion columns",
                ["GraphRegistryEdge"] =
                    "the graph edge slice added EntityAnalysisModelGuid, the model whose transactions make the edge",
                ["GraphRegistryEdgeVersion"] =
                    "the graph edge slice added EntityAnalysisModelGuid, carried into the version row",
                ["CaseKeyJournalTagJob"] = RemovedColumnReason,
                ["CaseNote"] = RemovedColumnReason,
                ["CaseWorkflowForm"] = TemplateDialectReason,
                ["CaseWorkflowFormVersion"] = TemplateDialectReason,
                ["CaseWorkflowDisplay"] = TemplateDialectReason,
                ["CaseWorkflowDisplayVersion"] = TemplateDialectReason,
                ["CaseWorkflowXPath"] =
                    "the case extraction slice added the source field and composition columns, written by the application",
                ["CaseWorkflowXPathVersion"] =
                    "the case extraction slice added the source field and composition columns, written by the application",
                ["EntityAnalysisModelVersion"] = KeptColumnReason,
                ["EntityApproval"] =
                    "the approvals required slice added RequiredApprovals, the number in force when the decision was recorded, written by the application on insert",
                ["ProcessHook"] = KeptColumnReason,
                ["RoleRegistry"] = DefaultTemplateGuidReason,
                ["RoleRegistryVersion"] = DefaultTemplateGuidReason,
                ["WorkingCalendar"] = DefaultTemplateGuidReason,
                ["VisualisationRegistry"] = KeptColumnReason,
                ["VisualisationRegistryDatasource"] =
                    "no migration drops a column, so the class maps the columns the platform no longer writes, skipped on insert and update, and permissions at the visualisation removed the association to the retired tile grants",
                ["VisualisationRegistryParameter"] =
                    "permissions at the visualisation removed the association to the retired parameter grants",
                ["VisualisationRegistryDatasourceVersion"] = KeptColumnReason,
                ["VisualisationRegistryDatasourceSeries"] = GridHiddenReason,
                ["DefaultVisualisationRegistryDatasourceSeries"] = GridHiddenReason,
                ["VisualisationRegistryVersion"] = KeptColumnReason,
                ["AskJoobyFile"] =
                    "the attachments slice added KindId and ParentAskJoobyFileId, written by the application",
                ["EntityAnalysisModelReprocessingRuleInstance"] =
                    "the reprocessing run record added the window, snapshot, rule, sample, outcome counts and failure category",
                ["CaseWorkflow"] = DurationPairReason,
                ["CaseWorkflowVersion"] = DurationPairReason,
                ["CaseWorkflowStatus"] = DurationPairReason,
                ["CaseWorkflowStatusVersion"] = DurationPairReason,
                ["CaseWorkflowChecklistItem"] = DurationPairReason,
                ["CaseWorkflowChecklistItemVersion"] = DurationPairReason,
                ["GraphRegistry"] = DurationPairReason,
                ["GraphRegistryVersion"] = DurationPairReason,
                ["ProcessBinding"] = DurationPairReason,
                ["EntityAnalysisModelReleaseHook"] =
                    "the decided hold message added the notification columns, written by the application when the release hook is saved",
                ["EntityAnalysisModelReleaseHookVersion"] =
                    "the decided hold message added the notification columns, written by the application when the release hook is saved",
                ["EntityAnalysisModelResponseElevationRange"] =
                    "the hold due time added the HoldPeriod columns, written by the application when the range is saved",
                ["EntityAnalysisModelResponseElevationRangeVersion"] =
                    "the hold due time added the HoldPeriod columns, written by the application when the range is saved",
                ["ProcessDefinition"] =
                    "the process type slice added ProcessTypeId, written by the application when the process is first saved",
                ["EntityRiskRatingRequest"] = "the entity rating evidence slice added SuggestedTierId and EvidenceJson",
                ["ModelDriftObservation"] =
                    "the model monitoring slice added the scoring model identity and the fixed baseline columns",
                ["AskJoobyAnalyticsInstance"] = MonitoringThresholdReason,
                ["AskJoobyAnalyticsInstanceVersion"] = MonitoringThresholdReason,
                ["EntityAnalysisModelHttpAdaptation"] = MonitoringThresholdReason,
                ["EntityAnalysisModelHttpAdaptationVersion"] = MonitoringThresholdReason,
                ["ExhaustiveSearchInstance"] = MonitoringThresholdReason,
                ["ExhaustiveSearchInstanceVersion"] = MonitoringThresholdReason,
                ["CaseWorkflowMacro"] =
                    "the macro message slice added SuccessMessage and FailureMessage, written by the application, and the macro holds no script, so Javascript is a kept column skipped on insert and update",
                ["CaseWorkflowMacroVersion"] =
                    "the macro message slice added SuccessMessage and FailureMessage, copied from CaseWorkflowMacro when a record is versioned, and Javascript is a kept column skipped on insert and update"
            };
    }
}