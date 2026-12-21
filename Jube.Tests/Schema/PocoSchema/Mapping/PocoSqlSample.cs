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
using System.Linq;

namespace Jube.Test.Schema.PocoSchema.Mapping
{
    public static class PocoSqlSample
    {
        public static readonly string[] Representative =
        [
            "ActivationWatcher", "Archive", "ArchiveEntityAnalysisModelAbstractionEntry", "ArchiveKey",
            "ArchiveKeyReindex",
            "ArchiveTag", "ArchiveVersion", "ApplicationLogEntry", "AskJoobyAnalyticsInstance", "AskJoobyConversation",
            "AskJoobyMemory", "AskJoobyMessage", "AskJoobyRagChunk", "AskJoobyToolCall", "CacheSetHash",
            "CachePayloadRemovalBatch",
            "CaptureQueueHealth", "Case", "CaseDecisionRequest", "CaseEvent", "CaseFile", "CaseKeyJournalPeer",
            "CaseNote",
            "CaseSuppression", "Country", "DotNetRuntimeMetric", "EntityAnalysisModel",
            "EntityAnalysisModelActivationRule",
            "EntityAnalysisModelListValue", "EntityAnalysisModelProcessingCounter", "EntityAnalysisModelSanction",
            "ExampleCustomerCaseManagement", "ExhaustiveInstanceDatasetUpload", "ExhaustiveSearchInstance",
            "ExhaustiveSearchInstanceTrialInstance", "GraphEdgeEvent", "GraphEntityMatch", "GraphNode",
            "HashCacheAssemblyInstanceEntry", "HaProxyServerStatus", "LocalCacheInstance", "PermissionSpecification",
            "PreservationSnapshot", "ProcessDecisionLog", "ProcessEmission", "RoleRegistry", "SessionCaseJournal",
            "TenantRegistry", "WafAttack"
        ];

        public static readonly string[] WithAddedColumns =
        [
            "CaseWorkflow", "CaseWorkflowFormEntry", "CaseWorkflowStatus", "CaseWorkflowStatusVersion",
            "CaseWorkflowVersion",
            "EntityAnalysisModelAbstractionCalculationVersion", "EntityAnalysisModelAbstractionRuleVersion",
            "EntityAnalysisModelActivationRule", "EntityAnalysisModelActivationRuleOverride",
            "EntityAnalysisModelActivationRuleVersion",
            "EntityAnalysisModelDictionaryKvp", "EntityAnalysisModelDictionaryKvpVersion",
            "EntityAnalysisModelDictionaryVersion",
            "EntityAnalysisModelGatewayRuleVersion", "EntityAnalysisModelHttpAdaptationVersion",
            "EntityAnalysisModelInlineFunctionVersion", "EntityAnalysisModelInlineScriptVersion",
            "EntityAnalysisModelListValueVersion", "EntityAnalysisModelListVersion", "EntityAnalysisModelOverride",
            "EntityAnalysisModelRequestXpath", "EntityAnalysisModelRequestXpathVersion",
            "EntityAnalysisModelSanctionVersion",
            "EntityAnalysisModelSearchKeyCalculationInstance", "EntityAnalysisModelTagVersion",
            "EntityAnalysisModelTtlCounter",
            "ExhaustiveSearchInstanceData", "ExhaustiveSearchInstancePromotedTrialInstance",
            "RoleRegistryPermissionVersion",
            "RoleRegistryVersion", "UserRegistry", "UserRegistryVersion", "VisualisationRegistryVersion"
        ];

        public static IReadOnlySet<string> Full =>
            Representative.Concat(WithAddedColumns).ToHashSet(StringComparer.Ordinal);
    }
}