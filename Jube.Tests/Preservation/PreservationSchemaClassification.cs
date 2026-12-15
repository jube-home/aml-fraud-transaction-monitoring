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
using System.Text.RegularExpressions;

namespace Jube.Test.Preservation
{
    internal static class PreservationSchemaClassification
    {
        public static readonly IReadOnlyList<(Regex Pattern, PreservationSchemaDisposition Disposition, string Reason)>
            Families =
            [
                Rule("(Version)$", PreservationSchemaDisposition.NotConfiguration,
                    "Audit copy of a row taken on each update. The export carries the current row and, where the entity " +
                    "is maker checker governed, its approval history; the superseded copies are not carried."),
                Rule("^(Resp|Patroni|Etcd|HaProxy|HAProxy|Docker|Postgres|DotNet|Overlay|Capture|Container|" +
                     "ApplicationLog|OpenTelemetryMetric|OpenTelemetryLogCounter|OtlpDispatch|HttpProcessingCounter|" +
                     "ArchiverStage|ArchiverWarning|CaseCreation|ModelInvokeWarning|EntityAnalysisAsynchronous|" +
                     "EntityAnalysisInstance|SessionCase|DynamicSqlQueryLog|UserLog|UserInTenantSwitchLog|" +
                     "BackgroundJobPerformanceCounter|BackgroundQueuePerformanceCounter|DynamicSqlPerformanceCounter|RespMessageQueuePerformanceCounter|" +
                     "FirstResponder|EnvironmentSetting|PlatformHold|RagHash|DefaultProvision$)",
                    PreservationSchemaDisposition.NotConfiguration,
                    "Telemetry, logs and sessions of one running environment; meaningless in another environment."),
                Rule(
                    "^(Cache|HashCache|LocalCache|GraphEdgeEvent|GraphBuildState|GraphCommunity|GraphEdge$|GraphNode|" +
                    "GraphPattern|GraphEntityMatch|TransactionInboundQueue|ActivationWatcher|ModelDriftObservation|" +
                    "SanctionEntry$|SanctionEntryImport|SanctionEntryRejection|SanctionRescreen)",
                    PreservationSchemaDisposition.NotConfiguration,
                    "Derived or queued runtime data of one environment (caches, graph derivations, queues, feeds, " +
                    "drift observations, sanction entries and their rescreens), rebuilt as transactions flow."),
                Rule("^(Archive|MockArchive|Example)", PreservationSchemaDisposition.NotConfiguration,
                    "Transaction archive or demonstration data; the export is configuration, never transactions."),
                Rule("^(Case(?!ReportProfile|SearchFilter|Workflow)|ErasureRequest|EntityRiskRating|Export$|Import$|" +
                     "PreservationDiff|PreservationSnapshot|PreservationOperation|PreservationPackage|DatasetReference)",
                    PreservationSchemaDisposition.NotConfiguration,
                    "Case data, business data supplied by the institution, or the audit of a governed operation; " +
                    "never carried by a configuration export."),
                Rule(
                    "^AskJooby(Conversation|Message|Run|ToolCall|ModelCall|Compaction|File|DataCache|Routing|TurnCost|" +
                    "WebSearchCall|OpenCorporatesCall|EmbeddingCall|RerankCall|WorkflowStep|AgentGuardRejection|Memory|" +
                    "RagChunk|Setting|PromptAddition|TurnEvent|TurnCommand|SeedProvenance)",
                    PreservationSchemaDisposition.NotConfiguration,
                    "Conversation, run, cost and memory data of Ask Jooby, its generated retrieval corpus, or the " +
                    "overrides of its operational limits and their history, which tune one running environment and " +
                    "are not carried to another; not configuration."),
                Rule("^AskJooby(ModelProfile|Benchmark)", PreservationSchemaDisposition.NotConfiguration,
                    "Candidate model profiles and their compatibility and benchmark runs, platform wide and runtime. " +
                    "A profile holds an api key bound to the server secret of one environment, so it is not portable " +
                    "and is never carried by a configuration export."),
                Rule("^UploadScanEvent$", PreservationSchemaDisposition.NotConfiguration,
                    "The record of uploads one environment refused and of its scanner not answering; not configuration."),
                Rule("^SeedProvenance$", PreservationSchemaDisposition.NotConfiguration,
                    "Bookkeeping of what the seeds of one database did, and where; it records the state of one environment " +
                    "and is meaningless in another, so a configuration export does not carry it."),
                Rule("^(Country|Currency|Language|PermissionSpecification|RuleScriptToken|DictionaryEvalExpression|" +
                     "DynamicSqlTokens|VersionInfo|DefaultVisualisationRegistry|DefaultProcessDefinition|DefaultRoleRegistry|DefaultWorkingCalendar)",
                    PreservationSchemaDisposition.NotConfiguration,
                    "Static platform data shipped by migrations, identical in every environment of one version."),
                Rule("^(TenantRegistry|UserRegistry|UserInTenant|UserNotification|RoleRegistryPermission$)",
                    PreservationSchemaDisposition.UserOwned,
                    "Identity, tenancy and notifications. Users are never carried (see Production Data and Role Import " +
                    "and Orphaned Users); tenant level switches on the tenant row are set by the landlord per " +
                    "environment."),
                Rule(
                    "^(AskJoobyAgentGuardRule|AskJoobyEndpointFee|AskJoobyRerankFee|AskJoobyErrata|SanctionEntrySource|" +
                    "SanctionStopToken|WafException|WafSignature|WafAttack|OpenTelemetryExclude|HttpResponseHeader|" +
                    "EntityAnalysisInlineScript)",
                    PreservationSchemaDisposition.InstallationWide,
                    "Installation wide settings of the landlord with no tenant column, or inline script code that a " +
                    "tenant export deliberately never carries; a tenant package cannot and should not set them."),
                Rule("^(CaseSearchFilter|GraphExploration|UserPreference)", PreservationSchemaDisposition.UserOwned,
                    "A search, exploration or preference saved by one user, private to that user; users are never carried.")
            ];

        public static readonly IReadOnlyDictionary<string, string> OpenGaps = new Dictionary<string, string>
        {
            ["SanctionExemption"] =
                "Per environment pending a uniform environment policy (owner, 2026-11-19): approved good-guy entries " +
                "that suppress a sanction match stay with the analysts of each environment.",
            ["ModelGovernanceRecord"] =
                "Per environment pending a uniform environment policy (owner, 2026-11-19): the append only " +
                "governance statement of each model, which feeds the model inventory, stays with " +
                "each environment.",
            ["CaseReportProfile"] =
                "Per environment pending a uniform environment policy (owner, 2026-11-19): how a regulatory report " +
                "is built for one FIU (template, schemas and code lists), append only and versioned, stays with " +
                "each environment."
        };

        private static (Regex, PreservationSchemaDisposition, string) Rule(string pattern,
            PreservationSchemaDisposition disposition, string reason)
        {
            return (new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant), disposition, reason);
        }
    }
}