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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum ProcessHookEventKind
    {
        [Description("Case created")] CaseCreated = 1,
        [Description("Case status changed")] CaseStatusChanged = 2,
        [Description("Case closed")] CaseClosed = 3,
        [Description("Case note added")] CaseNoteAdded = 4,
        [Description("Case form submitted")] CaseFormSubmitted = 5,
        [Description("Case assigned")] CaseAssigned = 6,
        [Description("Case escalated")] CaseEscalated = 7,

        [Description("Case checklist SLA breached")]
        CaseChecklistBreached = 8,

        [Description("Case research recorded")]
        CaseResearchRecorded = 9,
        [Description("Case diary changed")] CaseDiaryChanged = 10,

        [Description("Case payment hold decided")]
        CaseHoldDecided = 11,
        [Description("Case macro run")] CaseMacroRun = 12,

        [Description("Case override requested")]
        CaseOverrideRequested = 13,
        [Description("Case reopened")] CaseReopened = 14,
        [Description("Case override decided")] CaseOverrideDecided = 15,
        [Description("Process task overdue")] ProcessTaskOverdue = 16,

        [Description("Activation rule matched")]
        ActivationRuleMatched = 17
    }
}