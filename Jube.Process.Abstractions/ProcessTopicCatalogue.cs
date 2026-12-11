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

namespace Jube.Process.Abstractions
{
    public static class ProcessTopicCatalogue
    {
        public const string AgentPrefix = "jube.agent.";
        public const string StepPrefix = "jube.step.";
        public const string ToolPrefix = "jube.tool.";
        public const string CasePrefix = "jube.case.";
        public const string NotifyPrefix = "jube.notify.";
        public const string DecisionPrefix = "jube.decision.";
        public const string DecisionApply = DecisionPrefix + "apply";
        public const string DecisionReject = DecisionPrefix + "reject";
        public const string DecisionExpire = DecisionPrefix + "expire";
        public const string ApprovalPrefix = "jube.approval.";
        public const string ApprovalApprove = ApprovalPrefix + "approve";
        public const string ApprovalReject = ApprovalPrefix + "reject";
        public const string LlmPrefix = "jube.llm.";
        public const string LlmPrompt = LlmPrefix + "prompt";

        public static readonly IReadOnlyList<(string Key, string Name)> CaseOperations =
        [
            ("set-status", "Set case status"),
            ("assign", "Assign or lock case"),
            ("close", "Close case"),
            ("add-note", "Add case note"),
            ("run-macro", "Run case macro"),
            ("check-checklist-item", "Check checklist item"),
            ("release-hold", "Release held payment"),
            ("refuse-hold", "Refuse held payment")
        ];

        public static readonly IReadOnlyList<(string Key, string Name)> DecisionOperations =
        [
            ("apply", "Apply the requested decision"),
            ("reject", "Reject the requested decision"),
            ("expire", "Expire the requested decision")
        ];

        public static readonly IReadOnlyList<(string Key, string Name)> ApprovalOperations =
        [
            ("approve", "Approve the change as the people who reviewed it"),
            ("reject", "Reject the change")
        ];

        public static readonly IReadOnlyList<(string Key, string Name)> NotifyChannels =
        [
            ("email", "Send email"),
            ("sms", "Send SMS"),
            ("http", "Call web endpoint")
        ];
    }
}
