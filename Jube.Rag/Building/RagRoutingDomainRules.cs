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

namespace Jube.Rag.Building
{
    public static class RagRoutingDomainRules
    {
        private static readonly HashSet<string> generic = new(StringComparer.OrdinalIgnoreCase)
        {
            "Models", "Interfaces", "Exceptions", "Helpers", "Code", "Basic", "index", "Support", "Fixtures",
            "Abstractions"
        };

        private static readonly (string Domain, string[] Prefixes)[] rules =
        [
            ("case-workflow-admin", [
                "CaseWorkflow", "Process$", "ProcessEngine", "ProcessTemplate", "ProcessInstance",
                "ProcessDefinition", "ProcessTask", "ProcessOutbox", "ProcessDecision", "ProcessCatalogue",
                "ProcessFeature",
                "Fluxnova", "Bpmn", "WorkingCalendar"
            ]),
            ("model-risk", [
                "ModelDrift", "Exhaustive", "AdvancedAnalytics", "Analytics", "AnalyticalMethodology",
                "Accord", "Backtest", "HttpAdaptation", "Adaptation", "GraphRecall", "Drift", "Training", "R$"
            ]),
            ("assistant-admin", ["AskJooby", "Rag", "Pasture"]),
            ("case-analyst", ["Case", "Sanction", "Activation", "Suppression", "Narrative"]),
            ("data-analyst", ["Visualisation", "Charting", "Dashboard", "Report", "RegulatoryReport", "Graph"]),
            ("access-admin", [
                "User", "Role", "Permission", "Tenant", "Security", "Mfa", "ApiToken", "ApiKey",
                "Authentication", "SignIn", "Cryptography", "Tokenisation", "Preservation"
            ]),
            ("model-support", ["List", "Dictionary", "Tag", "Reprocess", "Sandbox", "InlineScript", "Script"]),
            ("model-admin", [
                "EntityAnalysisModel", "Model", "Engine", "Invoke", "Parser", "Abstraction", "Gateway",
                "TtlCounter", "TTLCounter", "RuleTaxonomy", "Rule", "Archive"
            ]),
            ("platform-ops", [
                "Cluster", "Cache", "RespMessage", "RespConnection", "RespMetric", "RespCall", "Resilient",
                "Monitoring", "OpenTelemetry", "Observability",
                "HealthCheck", "Helm", "DynamicEnvironment", "BackgroundJobs", "Migrations", "Migration", "docker",
                "PlatformHold", "Svirfd", "LoadTest", "Configuration", "Garnet", "Redis", "Postgres", "Patroni",
                "Etcd", "Queue", "Counter"
            ])
        ];

        public static byte? Resolve(string sourcePath)
        {
            var segments = sourcePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            for (var i = segments.Length - 1; i >= 0; i--)
            {
                var segment = Normalise(segments[i]);

                if (segment.Length == 0 || generic.Contains(segment))
                {
                    continue;
                }

                foreach (var (domain, prefixes) in rules)
                {
                    if (prefixes.Any(prefix => Matches(segment, prefix))
                        && RagChunkIds.TryRoutingDomain(domain, out var id))
                    {
                        return id;
                    }
                }
            }

            return null;
        }

        public static IEnumerable<string> Domains()
        {
            return rules.Select(rule => rule.Domain);
        }

        private static bool Matches(string segment, string prefix)
        {
            return prefix.EndsWith('$')
                ? segment.Equals(prefix[..^1], StringComparison.OrdinalIgnoreCase)
                : segment.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalise(string segment)
        {
            var name = segment.StartsWith("Jube.", StringComparison.Ordinal) ? segment[5..] : segment;
            var dot = name.IndexOf('.');

            return dot > 0 ? name[..dot] : name;
        }
    }
}