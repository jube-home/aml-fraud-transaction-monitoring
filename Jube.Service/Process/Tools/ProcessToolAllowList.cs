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

namespace Jube.Service.Process.Tools
{
    public static class ProcessToolAllowList
    {
        public const int Version = 1;

        public const string DeleteReason =
            "Deleting is never offered to a process; a person deletes things deliberately.";

        public const string UnlistedWriteReason =
            "Changing data is offered to a process only where it is deliberately listed, and this is not.";

        public const string LandlordReason =
            "Reserved for the platform operator, which a process never runs as.";

        public const string UnbindableReason =
            "Needs a live conversation or a dependency a process cannot supply, so it is not bound for agents here either.";

        public const string ConversationOnlyReason =
            "Bound by the Ask Jooby conversation itself (preservation, memory, files, chat records) rather than offered as a service tool, and never offered to a process.";

        public static readonly IReadOnlySet<string> Writes = new HashSet<string>(StringComparer.Ordinal)
        {
            "CaseUpdate",
            "CaseNoteInsert",
            "CaseWorkflowMacroExecutionExecute",
            "CaseChecklistCheck",
            "CaseChecklistUncheck",
            "CaseHoldRelease",
            "CaseHoldRefuse",
            "ProcessInstanceStart",
            "EntityRiskRatingProposeForCase"
        };

        public static readonly IReadOnlySet<string> Unbindable = new HashSet<string>(StringComparer.Ordinal)
        {
            "AskJoobyConversationCreate",
            "AskJoobyConversationGetMessages",
            "AskJoobyConversationList",
            "AskJoobyConversationSendMessage",
            "IconsGet",
            "UserRegistryApiKeyDelete",
            "UserRegistryApiKeyListByUserRegistryId"
        };
    }
}
