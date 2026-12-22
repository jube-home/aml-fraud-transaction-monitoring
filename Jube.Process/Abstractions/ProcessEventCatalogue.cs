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

using Jube.Process.Abstractions.Models;

namespace Jube.Process.Abstractions
{
    public static class ProcessEventCatalogue
    {
        public const int MaximumVariables = 40;
        public const int MaximumBusinessKeyCharacters = 100;

        private static readonly IReadOnlyDictionary<ProcessEventKind, (string Name, string[] Variables)> declared =
            new Dictionary<ProcessEventKind, (string, string[])>
            {
                [ProcessEventKind.CaseCreated] = ("Case created",
                    ["caseId", "caseWorkflowId", "caseKey", "caseKeyValue", "priority", "status"]),
                [ProcessEventKind.CaseStatusChanged] = ("Case status changed",
                [
                    "caseId", "caseWorkflowId", "caseKeyValue", "priority", "status", "statusGuid",
                    "previousStatus", "changedByEngine"
                ]),
                [ProcessEventKind.CaseClosed] = ("Case closed",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "closeReason", "closedByEngine"]),
                [ProcessEventKind.CaseNoteAdded] = ("Case note added",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "noteId", "actionId", "actionGuid"]),
                [ProcessEventKind.CaseFormSubmitted] = ("Case form submitted",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "formId", "formGuid", "formEntryId"]),
                [ProcessEventKind.CaseAssigned] = ("Case assigned",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "assignedTo", "previousAssignee", "locked"]),
                [ProcessEventKind.CaseEscalated] = ("Case escalated",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "previousStatus", "status", "priority"]),
                [ProcessEventKind.CaseChecklistBreached] = ("Case checklist SLA breached",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "itemId", "itemName", "checklistName", "dueDate"]),
                [ProcessEventKind.CaseResearchRecorded] = ("Case research recorded",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "researchId", "source"]),
                [ProcessEventKind.CaseDiaryChanged] = ("Case diary changed",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "diaryDate", "cleared"]),
                [ProcessEventKind.CaseHoldDecided] = ("Case payment hold decided",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "decision", "holdState"]),
                [ProcessEventKind.CaseMacroRun] = ("Case macro run",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "macroId", "macroGuid", "macroName"]),
                [ProcessEventKind.CaseOverrideRequested] = ("Case override requested",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "overrideId", "overrideKey"]),
                [ProcessEventKind.CaseReopened] = ("Case reopened",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "priority", "status", "previousStatus"]),
                [ProcessEventKind.CaseOverrideDecided] = ("Case override decided",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "overrideId", "decision"]),
                [ProcessEventKind.ProcessTaskOverdue] = ("Process task overdue",
                    ["caseId", "caseWorkflowId", "caseKeyValue", "taskName", "taskKey", "dueDate", "processKey"]),
                [ProcessEventKind.ActivationRuleMatched] = ("Activation rule matched",
                [
                    "entityAnalysisModelInstanceEntryGuid", "entityAnalysisModelId", "entityAnalysisModelGuid",
                    "entityAnalysisModelName", "activationRuleId", "activationRuleGuid", "activationRuleName",
                    "processDefinitionKey", "responseElevation", "forced", "referenceDate"
                ])
            };

        public static IReadOnlyList<ProcessEventKind> Kinds { get; } = [.. declared.Keys.Order()];

        public static string Name(ProcessEventKind kind)
        {
            return declared.TryGetValue(kind, out var entry) ? entry.Name : kind.ToString();
        }

        public static bool IsDeclared(ProcessEventKind kind)
        {
            return declared.ContainsKey(kind);
        }

        public static IReadOnlyList<string> Variables(ProcessEventKind kind)
        {
            return declared.TryGetValue(kind, out var entry) ? entry.Variables : [];
        }
    }
}