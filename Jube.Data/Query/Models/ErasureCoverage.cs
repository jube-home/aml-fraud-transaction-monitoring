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
using Jube.Data.Poco;

namespace Jube.Data.Query.Models
{
    public static class ErasureCoverage
    {
        public static readonly string[] FamilyPatterns = ["^Process[A-Z]", "^WorkingCalendar", "^CaseDecisionRequest$"];

        public static readonly IReadOnlyDictionary<Type, string> Erased = new Dictionary<Type, string>
        {
            [typeof(ProcessInstance)] = "EndedNote is cleared for the instances of the subject's cases.",
            [typeof(ProcessStepLedger)] = "ResultJson and Message are cleared; they carry agent answers and step output.",
            [typeof(ProcessOutbox)] = "VariablesJson is cleared and a row not yet delivered is made Dead so it cannot fire.",
            [typeof(ProcessEmission)] = "EventJson is replaced with an empty object; it carried the case key value.",
            [typeof(ProcessDecisionLog)] =
                "Rows for the subject's cases, or carrying the subject's key value, are deleted; the inputs and outputs of a decision carried case values.",
            [typeof(CaseDecisionRequest)] = "PayloadJson, FingerprintJson and DecisionReason are cleared."
        };

        public static readonly IReadOnlyDictionary<Type, string> Retained = new Dictionary<Type, string>
        {
            [typeof(AskJoobyConversation)] = "retained for regulatory compliance (owner, 2026-11-19)",
            [typeof(AskJoobyMessage)] = "retained for regulatory compliance (owner, 2026-11-19)",
            [typeof(AskJoobyRun)] = "retained for regulatory compliance (owner, 2026-11-19)",
            [typeof(AskJoobyToolCall)] = "retained for regulatory compliance (owner, 2026-11-19)",
            [typeof(AskJoobyMemory)] = "retained for regulatory compliance (owner, 2026-11-19)",
            [typeof(AskJoobyDataCache)] = "retained for regulatory compliance (owner, 2026-11-19)"
        };

        public static readonly IReadOnlyDictionary<Type, string> Excluded = new Dictionary<Type, string>
        {
            [typeof(ProcessDefinition)] =
                "Configuration. A process definition holds no data about a data subject; it is carried by Preservation.",
            [typeof(ProcessDefinitionVersion)] =
                "Configuration. The BPMN or DMN text of a version holds no data about a data subject.",
            [typeof(ProcessBinding)] =
                "Configuration. Names a case workflow status or form and the process to start; no subject data.",
            [typeof(ProcessHook)] =
                "Configuration. An event to process mapping set by an administrator; no subject data.",
            [typeof(ProcessOffer)] =
                "Configuration. The processes offered for a case status; no subject data.",
            [typeof(ProcessTaskCompletion)] =
                "Staff data only. The engine task id, the staff user who completed it and when; the form entry it filed " +
                "is a case record and the engine task is erased with its instance.",
            [typeof(ProcessTaskClaim)] =
                "Staff data only. Who holds a task and since when; the row is removed when the task is released.",
            [typeof(ProcessTaskEmail)] =
                "Staff data only. Which staff user was emailed about which engine task; the body is never stored.",
            [typeof(WorkingCalendar)] = "Configuration. Working hours of a tenant; no subject data.",
            [typeof(WorkingCalendarDay)] = "Configuration. Working hours of a tenant; no subject data.",
            [typeof(WorkingCalendarHoliday)] = "Configuration. Holidays of a tenant; no subject data."
        };
    }
}
