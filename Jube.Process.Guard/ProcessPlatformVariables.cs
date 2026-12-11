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

using Jube.Process.Abstractions;

namespace Jube.Process.Guard
{
    public static class ProcessPlatformVariables
    {
        private static readonly string[] platform =
        [
            "jubeInitiator", "jubeRunAs", "jubeDefinitionVersion", "jubeProcessInstance",
            "caseId", "caseKey", "caseKeyValue", "caseWorkflowId", "caseWorkflowGuid", "status", "priority",
            "value1", "value2", "value3", "value4", "value5", "value6",
            "requestId", "decision", "requester", "requiredApprovers", "closedReasonId", "closedReasonNote",
            "statusGuid", "previousStatusGuid", "holdEntryGuid", "reason", "formGuid", "formId", "macroGuid",
            "macroId", "actionGuid", "actionId",
            "approvalKind", "approvalKindName", "entityId", "version", "modelId", "maker"
        ];

        public static IReadOnlySet<string> Names { get; } = platform
            .Concat(ProcessEventCatalogue.Kinds.SelectMany(ProcessEventCatalogue.Variables))
            .ToHashSet(StringComparer.Ordinal);
    }
}
