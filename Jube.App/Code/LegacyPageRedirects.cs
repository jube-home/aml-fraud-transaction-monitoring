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
using Microsoft.AspNetCore.Http;

namespace Jube.App.Code
{
    public static class LegacyPageRedirects
    {
        private const string Telemetry = "/administration/telemetry";
        private const string Performance = "/administration/performance";
        private const string Security = "/administration/security";
        private const string Models = "/models";

        public static readonly IReadOnlyDictionary<string, string> Targets =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["/Account/ChangePassword"] = "/account/password",
                ["/Account/Login"] = "/login",
                ["/Account/Logout"] = "/login",
                ["/Administration/ApplicationLogEntry"] = Telemetry,
                ["/Administration/ArchiverStagePerformanceCounter"] = Performance,
                ["/Administration/ArchiverWarning"] = Performance,
                ["/Administration/CaptureQueueHealth"] = "/cases/queue-health",
                ["/Administration/CaseCreationStagePerformanceCounter"] = Performance,
                ["/Administration/CaseCreationWarning"] = Performance,
                ["/Administration/ContainerLogEntry"] = Telemetry,
                ["/Administration/DockerContainerMetric"] = Telemetry,
                ["/Administration/DockerEvent"] = Telemetry,
                ["/Administration/DockerHostMetric"] = Telemetry,
                ["/Administration/DotNetRuntimeMetric"] = Telemetry,
                ["/Administration/EntityAnalysisAsynchronousQueueBalance"] = Performance,
                ["/Administration/EntityAnalysisModelAsynchronousQueueBalance"] = Performance,
                ["/Administration/EntityAnalysisModelProcessingCounter"] = Performance,
                ["/Administration/EntityAnalysisModelResponseTimePipelineCounter"] = Performance,
                ["/Administration/EntityAnalysisModelStagePerformanceCounter"] = Performance,
                ["/Administration/EntityAnalysisModelTaskPerformanceCounter"] = Performance,
                ["/Administration/EtcdClusterEvent"] = Telemetry,
                ["/Administration/EtcdMemberStatus"] = Telemetry,
                ["/Administration/Frame/ChangePassword"] = "/account/password",
                ["/Administration/Frame/RoleRegistryPermission"] = Security,
                ["/Administration/Frame/UserRegistry"] = Security,
                ["/Administration/Frame/VisualisationRegistryDatasource"] = "/visualisation",
                ["/Administration/Frame/VisualisationRegistryParameter"] = "/visualisation",
                ["/Administration/HaProxyReachabilityProbe"] = Telemetry,
                ["/Administration/HaProxyServerStatus"] = Telemetry,
                ["/Administration/HttpProcessingCounter"] = Performance,
                ["/Administration/ModelInvokeWarning"] = Performance,
                ["/Administration/OpenTelemetryExclude"] = Telemetry,
                ["/Administration/OpenTelemetryLogCounter"] = Telemetry,
                ["/Administration/OpenTelemetryMetric"] = Telemetry,
                ["/Administration/OtlpDispatchCounter"] = Telemetry,
                ["/Administration/OverlayNetworkTaskDrift"] = Telemetry,
                ["/Administration/PatroniClusterEvent"] = Telemetry,
                ["/Administration/PatroniMemberStatus"] = Telemetry,
                ["/Administration/PostgresActivity"] = Telemetry,
                ["/Administration/PostgresIndexStatistics"] = Telemetry,
                ["/Administration/PostgresLogEntry"] = Telemetry,
                ["/Administration/PostgresMetric"] = Telemetry,
                ["/Administration/PostgresReplicationStatus"] = Telemetry,
                ["/Administration/PostgresStatementStatistics"] = Telemetry,
                ["/Administration/PostgresTableStatistics"] = Telemetry,
                ["/Administration/Preservation"] = "/administration/preservation",
                ["/Administration/PreservationSnapshot"] = "/preservation/snapshots",
                ["/Administration/RedisCallCounter"] = Telemetry,
                ["/Administration/RedisConnectionEvent"] = Telemetry,
                ["/Administration/RedisConnectionMultiplexerMetric"] = Telemetry,
                ["/Administration/RedisMetric"] = Telemetry,
                ["/Administration/RedisSentinelEvent"] = Telemetry,
                ["/Administration/RedisSentinelStatus"] = Telemetry,
                ["/Administration/RedisSlowOperation"] = Telemetry,
                ["/Administration/RoleRegistry"] = Security,
                ["/Administration/SanctionsLoader"] = "/administration/sanctions-loader",
                ["/Administration/TenantRegistry"] = "/administration/tenants",
                ["/Administration/UserLogin"] = Telemetry,
                ["/Administration/UserLogout"] = Telemetry,
                ["/Administration/VisualisationRegistry"] = "/visualisation",
                ["/Administration/WafAttack"] = Telemetry,
                ["/AskJooby"] = "/ask-jooby",
                ["/Case/Case"] = "/cases",
                ["/Case/CaseSearch"] = "/cases",
                ["/Copyright"] = "/home",
                ["/Error"] = "/home",
                ["/HttpProcessingCounter"] = Performance,
                ["/Index"] = "/home",
                ["/Model/AdvancedAnalytics"] = Models,
                ["/Model/EntityAnalysisModel"] = Models,
                ["/Model/EntityAnalysisModelSample"] = Models,
                ["/Model/Frame/CaseWorkflow"] = Models,
                ["/Model/Frame/CaseWorkflowAction"] = Models,
                ["/Model/Frame/CaseWorkflowDisplay"] = Models,
                ["/Model/Frame/CaseWorkflowFilter"] = Models,
                ["/Model/Frame/CaseWorkflowForm"] = Models,
                ["/Model/Frame/CaseWorkflowMacro"] = Models,
                ["/Model/Frame/CaseWorkflowStatus"] = Models,
                ["/Model/Frame/CaseWorkflowXPath"] = Models,
                ["/Model/Frame/EntityAnalysisModelAbstractionCalculation"] = Models,
                ["/Model/Frame/EntityAnalysisModelAbstractionRule"] = Models,
                ["/Model/Frame/EntityAnalysisModelActivationRule"] = Models,
                ["/Model/Frame/EntityAnalysisModelAdaptation"] = Models,
                ["/Model/Frame/EntityAnalysisModelDictionary"] = Models,
                ["/Model/Frame/EntityAnalysisModelGatewayRule"] = Models,
                ["/Model/Frame/EntityAnalysisModelInlineFunction"] = Models,
                ["/Model/Frame/EntityAnalysisModelInlineScript"] = Models,
                ["/Model/Frame/EntityAnalysisModelList"] = Models,
                ["/Model/Frame/EntityAnalysisModelReprocessingRule"] = Models,
                ["/Model/Frame/EntityAnalysisModelRequestXPath"] = Models,
                ["/Model/Frame/EntityAnalysisModelSanction"] = Models,
                ["/Model/Frame/EntityAnalysisModelTag"] = Models,
                ["/Model/Frame/EntityAnalysisModelTtlCounter"] = Models,
                ["/Model/Frame/Exhaustive"] = Models,
                ["/Model/Integrity"] = Models,
                ["/Model/Override"] = "/override",
                ["/Sanction/Search"] = "/sanctions",
                ["/Tree"] = Models,
                ["/Visualisation/Visualisation"] = "/visualisation",
                ["/Visualisation/VisualisationDirectory"] = "/visualisation",
                ["/Watcher/Activation"] = "/watcher"
            };

        public static string Resolve(PathString path, IQueryCollection query)
        {
            var page = path.Value?.TrimEnd('/') ?? string.Empty;

            if (!Targets.TryGetValue(page, out var target) || page.Equals(target, StringComparison.Ordinal))
            {
                return null;
            }

            if (target == "/login")
            {
                var redirectUrl = query["RedirectUrl"].ToString();

                return IsLocal(redirectUrl) ? $"/login?redirect={Uri.EscapeDataString(redirectUrl)}" : target;
            }

            if (path.Equals("/Case/Case", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(query["CaseId"].ToString(), out var caseId) && caseId > 0)
            {
                return $"/cases/{caseId}";
            }

            if (path.Equals("/Visualisation/Visualisation", StringComparison.OrdinalIgnoreCase)
                && Guid.TryParse(query["Guid"].ToString(), out var guid))
            {
                return $"/visualisation/{guid}";
            }

            return target;
        }

        public static bool IsLocal(string url)
        {
            return !string.IsNullOrEmpty(url) && url[0] == '/'
                                              && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
        }
    }
}