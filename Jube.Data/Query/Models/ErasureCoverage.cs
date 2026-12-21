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
using Jube.Data.Poco;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.Models
{
    public static class ErasureCoverage
    {
        private const string ConfigurationReason =
            "Configuration. Defines how cases of a workflow are handled and holds no data about a data subject.";

        private const string CaseRecordReason =
            "A record of the case. As case notes, files and events do, it stays with the case after an erasure, " +
            "and leaves only through the retention periods, never while the case is under legal hold.";

        private const string ReportReason =
            "A regulatory report. It is kept to meet the legal obligation that required it to be filed, and an " +
            "erasure does not reach it; the retention of a filed report is a decision of the deployer.";

        private const string TelemetryReason =
            "System monitoring of case creation. It carries no data about a data subject and is removed by the " +
            "infrastructure health metrics purge.";

        private const string LegacyLogReason =
            "A log of case search commands, with their timing and error, from earlier versions. Nothing in the platform " +
            "writes to it now, it is denied to dynamic SQL, and it is a record of the search and not of a data subject.";

        private static readonly IReadOnlyDictionary<Type, string> caseConfiguration = Reason(ConfigurationReason,
            typeof(CaseWorkflow), typeof(CaseWorkflowVersion), typeof(CaseWorkflowRole), typeof(CaseWorkflowAction),
            typeof(CaseWorkflowActionRole), typeof(CaseWorkflowActionVersion), typeof(CaseWorkflowChecklist),
            typeof(CaseWorkflowChecklistVersion), typeof(CaseWorkflowChecklistItem),
            typeof(CaseWorkflowChecklistItemVersion), typeof(CaseWorkflowDisplay), typeof(CaseWorkflowDisplayRole),
            typeof(CaseWorkflowDisplayVersion), typeof(CaseWorkflowFilter), typeof(CaseWorkflowFilterRole),
            typeof(CaseWorkflowFilterVersion), typeof(CaseWorkflowForm), typeof(CaseWorkflowFormRole),
            typeof(CaseWorkflowFormVersion), typeof(CaseWorkflowFormValidator),
            typeof(CaseWorkflowFormValidatorVersion), typeof(CaseWorkflowMacro), typeof(CaseWorkflowMacroRole),
            typeof(CaseWorkflowMacroVersion),
            typeof(CaseWorkflowStatus), typeof(CaseWorkflowStatusRole), typeof(CaseWorkflowStatusVersion),
            typeof(CaseWorkflowXPath), typeof(CaseWorkflowXPathRole), typeof(CaseWorkflowXPathVersion),
            typeof(CaseReportProfile));

        private static readonly IReadOnlyDictionary<Type, string> caseRecords = Reason(CaseRecordReason,
            typeof(CaseAgentReplay), typeof(CaseAgentReplayResult), typeof(CaseAgentReplayResultNote),
            typeof(CaseAgentRun), typeof(CaseAnalystAssessment), typeof(CaseChecklistEvent),
            typeof(CaseChecklistItem), typeof(CaseChecklistOverride), typeof(CaseEvent), typeof(CaseFile),
            typeof(CaseKeyJournalPeer), typeof(CaseKeyJournalPin),
            typeof(CaseKeyJournalReplay), typeof(CaseKeyJournalTagJob), typeof(CaseKeyJournalTagJobRow),
            typeof(CaseLink), typeof(CaseNote), typeof(CaseQaReview), typeof(CaseResearch),
            typeof(CaseResearchCitation), typeof(CaseRiskAssessment), typeof(CaseSearchFilter),
            typeof(CaseServiceLevelBreach), typeof(CaseSimilarityComponent), typeof(CaseSimilarityComponentFrequency),
            typeof(CaseStatusTransition), typeof(CaseSuppression), typeof(CaseSuppressionApproval),
            typeof(CaseSuppressionTarget), typeof(CaseSuppressionTransaction), typeof(CaseSuppressionVersion),
            typeof(CaseTag), typeof(CaseView), typeof(CaseWorkflowDispatch), typeof(CaseWorkflowFormEntry),
            typeof(CaseWorkflowFormEntryValue));

        private static readonly IReadOnlyDictionary<Type, string> caseReports = Reason(ReportReason,
            typeof(CaseReport), typeof(CaseReportVersion), typeof(CaseReportApproval), typeof(CaseReportFeedback));

        private static readonly IReadOnlyDictionary<Type, string> telemetry = Reason(TelemetryReason,
            typeof(CaseCreationStagePerformanceCounter), typeof(CaseCreationWarning));

        private static readonly IReadOnlyDictionary<Type, string> legacyLogs = Reason(LegacyLogReason,
            typeof(CaseExecutionLog));

        private static readonly IReadOnlyDictionary<Type, string> purged = new Dictionary<Type, string>
        {
            [typeof(SanctionRescreenRun)] =
                "A count of one rescreen pass and the import watermark it reached; no name is held. Purged by OperationalLogRetentionDays.",
            [typeof(SanctionRescreenHit)] =
                "Holds the screened name for a match found by the rescreen, kept only as a finding for review and purged " +
                "by OperationalLogRetentionDays, thirty days by default.",
            [typeof(UserNotification)] =
                "A staff notification naming a case and the staff who must act. A resolved or dismissed notification is " +
                "purged by UserNotificationRetentionDays, and one for a case under legal hold is kept."
        };

        private static Dictionary<Type, string> Reason(string reason, params Type[] types)
        {
            return types.ToDictionary(t => t, _ => reason);
        }

        private static Dictionary<Type, string> Combine(Dictionary<Type, string> own,
            params IReadOnlyDictionary<Type, string>[] others)
        {
            foreach (var other in others)
            {
                foreach (var (type, reason) in other)
                {
                    own.Add(type, reason);
                }
            }

            return own;
        }

        public static readonly string[] FamilyPatterns =
            ["^Process[A-Z]", "^WorkingCalendar", "^Case", "^SanctionRescreen", "^UserNotification$"];

        public static readonly IReadOnlyDictionary<Type, string> Erased = new Dictionary<Type, string>
        {
            [typeof(ProcessInstance)] = "EndedNote is cleared for the instances of the subject's cases.",
            [typeof(ProcessStepLedger)] =
                "ResultJson and Message are cleared; they carry agent answers and step output.",
            [typeof(ProcessOutbox)] =
                "VariablesJson is cleared and a row not yet delivered is made Dead so it cannot fire.",
            [typeof(ProcessEmission)] = "EventJson is replaced with an empty object; it carried the case key value.",
            [typeof(ProcessDecisionLog)] =
                "Rows for the subject's cases, or carrying the subject's key value, are deleted; the inputs and outputs of a decision carried case values.",
            [typeof(CaseDecisionRequest)] = "PayloadJson, FingerprintJson and DecisionReason are cleared.",
            [typeof(Case)] =
                "The payload copy Json is cleared on closed cases raised from the subject's transactions or opened on the same key value."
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

        public static readonly IReadOnlyDictionary<Type, string> Excluded = Combine(new Dictionary<Type, string>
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
        }, caseConfiguration, caseRecords, caseReports, telemetry, legacyLogs, purged);
    }
}