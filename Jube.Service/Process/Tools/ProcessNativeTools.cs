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
using Jube.Service.Process.Tools.Models;

namespace Jube.Service.Process.Tools
{
    public static class ProcessNativeTools
    {
        public const string MessageCorrelateName = "ProcessMessageCorrelate";
        public const int MessagePermission = 82;

        private const string SavedAs = "Saves a small confirmation that later arrows can use.";

        private static ProcessToolParameterEntry Text(string name, string description, bool required = false)
        {
            return new ProcessToolParameterEntry(name, description, "string", required, []);
        }

        private static ProcessToolParameterEntry Number(string name, string description)
        {
            return new ProcessToolParameterEntry(name, description, "integer", false, []);
        }

        public static readonly IReadOnlyList<ProcessToolEntry> All =
        [
            new("NotifyEmail", ProcessToolGroups.Notifications, "Send an email",
                "Sends an email through the configured mail server. The recipient addresses can be a process variable.",
                true, [],
                [
                    Text("to", "One or more email addresses separated by commas."),
                    Text("subject", "The subject line."),
                    Text("body", "The message, in plain text.")
                ], SavedAs, ProcessTopicCatalogue.NotifyPrefix + "email"),
            new("NotifySms", ProcessToolGroups.Notifications, "Send a text message",
                "Sends a text message through the configured SMS gateway.", true, [],
                [
                    Text("to", "The telephone number."),
                    Text("body", "The message, in plain text.")
                ], SavedAs, ProcessTopicCatalogue.NotifyPrefix + "sms"),
            new("NotifyHttp", ProcessToolGroups.Notifications, "Call a web address",
                "Calls a web address with the get or post method, subject to the platform's outbound policy.", true, [],
                [
                    Text("url", "The address to call."),
                    new ProcessToolParameterEntry("method", "get or post. Post is the default.", "string", false,
                        ["get", "post"]),
                    Text("body", "The body to post.")
                ], SavedAs, ProcessTopicCatalogue.NotifyPrefix + "http"),
            new("DecisionApply", ProcessToolGroups.Approvals, "Apply the requested decision",
                "Applies a case decision request, such as a close or a status move, once enough people other than " +
                "the requester have approved it. Only for a process started for a decision request.",
                true, [],
                [
                    Number("requestId", "The decision request. Taken from the process when it was started for one."),
                    Number("requiredApprovers", "How many other people must have approved it, from 1 to 10.")
                ], SavedAs, ProcessTopicCatalogue.DecisionApply),
            new("DecisionReject", ProcessToolGroups.Approvals, "Reject the requested decision",
                "Rejects a case decision request and tells the requester. Only for a process started for a decision request.",
                true, [],
                [
                    Number("requestId", "The decision request. Taken from the process when it was started for one."),
                    Text("reason", "Why it was rejected.")
                ], SavedAs, ProcessTopicCatalogue.DecisionReject),
            new("ApprovalApprove", ProcessToolGroups.Approvals, "Approve the change as its reviewers",
                "Records the approval of a change to a model, as each person who reviewed it, through the ordinary " +
                "approval service. Only for a process started for a change awaiting approval.",
                true, [],
                [
                    Number("requiredApprovers", "How many reviewers other than the maker must approve, from 1 to 10.")
                ], SavedAs, ProcessTopicCatalogue.ApprovalApprove),
            new("ApprovalReject", ProcessToolGroups.Approvals, "Reject the change",
                "Rejects a change to a model that is awaiting approval. Only for a process started for such a change.",
                true, [],
                [
                    Text("reason", "Why it was rejected.")
                ], SavedAs, ProcessTopicCatalogue.ApprovalReject),
            new(MessageCorrelateName, ProcessToolGroups.Processes, "Send a message to a waiting process",
                "Wakes another process that is waiting for a message of this name, matched by its business key, " +
                "for example a case id. Needs the permission to start processes.",
                true, [MessagePermission],
                [
                    Text("messageName", "The name of the message the other process waits for.", true),
                    Text("businessKey", "What the other process is about, such as a case id. Defaults to this process's own.")
                ], "Saves whether a waiting process received the message.", null)
        ];
    }
}
