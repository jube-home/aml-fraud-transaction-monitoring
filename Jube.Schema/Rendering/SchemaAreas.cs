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

using System.Collections.Immutable;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Rendering
{
    public static class SchemaAreas
    {
        public const int MaximumInOther = 40;

        public static readonly SchemaArea Other = new("Other", "Other", 99,
            "Tables that belong to no other area.", []);

        public static readonly ImmutableArray<SchemaArea> All =
        [
            new("Models", "Models", 1,
                "Entity analysis models, their rules, lists, dictionaries, counters and every version of each.",
                [
                    "EntityAnalysis", "DictionaryEval", "DatasetReference", "ActivationWatcher", "RuleScriptToken",
                    "ModelInvokeWarning"
                ]),
            new("Archive", "Archive", 2,
                "The archive of processed transactions, its keys and its tags.",
                ["Archive", "MockArchive"]),
            new("Cases", "Cases", 3,
                "Cases, their notes, files, events, research, reports, risk assessments and suppressions, and the key journal.",
                ["Case", "SessionCase"]),
            new("Case Workflows", "CaseWorkflows", 4,
                "The workflows that govern cases: actions, displays, filters, forms, macros, statuses and checklists.",
                ["CaseWorkflow"]),
            new("Ask Jooby", "AskJooby", 5,
                "Ask Jooby conversations, messages, memory, runs, tool calls, costs, settings and the retrieval corpus.",
                ["AskJooby", "SeedProvenance", "RagHash"]),
            new("Advanced Analytics", "AdvancedAnalytics", 6,
                "AdvancedAnalytics training runs and their metrics, trials, variables and cached results.",
                ["AdvancedAnalytics"]),
            new("Exhaustive", "Exhaustive", 7,
                "Exhaustive search instances, their data, trials, variables, histograms and promoted models.",
                ["Exhaustive"]),
            new("Graph", "Graph", 8,
                "The entity graph: nodes, edges, communities, patterns and the registries that build them.",
                ["Graph"]),
            new("Process", "Process", 9,
                "Process definitions, instances, task claims, hooks, offers and working calendars.",
                ["Process", "WorkingCalendar"]),
            new("Sanctions", "Sanctions", 10,
                "Sanction entries, their sources, imports, exemptions and rescreening.",
                ["Sanction"]),
            new("Visualisation", "Visualisation", 11,
                "Visualisation registries, their data sources, parameters, roles and execution logs.",
                ["Visualisation"]),
            new("Cache", "Cache", 12,
                "Cache tables written by the engine, the removal batches that trim them and the local cache instances.",
                ["Cache", "HashCacheAssembly", "LocalCache"]),
            new("Security and Tenancy", "Security", 13,
                "Users, roles, permissions, tenants, logins and notifications.",
                ["User", "Role", "Tenant", "PermissionSpecification"]),
            new("Governance", "Governance", 14,
                "Entity risk rating, approvals, model governance, erasure and preservation.",
                [
                    "EntityApproval", "EntityRiskRating", "ModelGovernance", "ErasureRequest", "Preservation",
                    "ModelDrift"
                ]),
            new("Monitoring", "Monitoring", 15,
                "Performance counters, health probes, container, database and cache telemetry, logs and the web application firewall.",
                [
                    "BackgroundJob", "BackgroundQueue", "CaptureQueueHealth", "CaseCreationStage", "ContainerLog",
                    "Docker", "DotNetRuntime", "DynamicSqlPerformance", "EntityAnalysisAsynchronousQueueBalance",
                    "EntityAnalysisInstance", "EntityAnalysisModelAsynchronousQueueBalance",
                    "EntityAnalysisModelEngineSnapshot", "EntityAnalysisModelProcessingCounter",
                    "EntityAnalysisModelResponseTimePipelineCounter", "EntityAnalysisModelStagePerformanceCounter",
                    "EntityAnalysisModelSynchronisation", "EntityAnalysisModelTaskPerformanceCounter", "Etcd",
                    "HaProxy", "HAProxy", "HttpProcessingCounter", "HttpResponseHeader", "OpenTelemetry", "Otlp",
                    "OverlayNetwork", "Patroni", "PostgresLog", "PostgresMetric", "PostgresReplication", "Resp",
                    "ApplicationLog", "UploadScan", "Waf"
                ]),
            new("Platform", "Platform", 16,
                "Environment settings, platform holds, first responder checks, reference data, imports and exports, and example tables.",
                [
                    "EnvironmentSetting", "PlatformHold", "FirstResponder", "Country", "Currency", "Language",
                    "DynamicSql", "Example", "Import", "Export", "TransactionInboundQueue"
                ])
        ];

        public static SchemaArea For(string relation)
        {
            var best = All
                .SelectMany(area => area.Prefixes.Select(prefix => (Area: (SchemaArea?)area, Prefix: prefix)))
                .Where(match => match.Prefix.Length > 0 && relation.StartsWith(match.Prefix, StringComparison.Ordinal))
                .OrderByDescending(match => match.Prefix.Length)
                .FirstOrDefault();

            return best.Area ?? Other;
        }

        public static IEnumerable<SchemaArea> WithOther => All.Add(Other);
    }
}