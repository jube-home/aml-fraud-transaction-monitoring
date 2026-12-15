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

namespace Jube.Data.Helpers
{
    public static class RetentionSql
    {
        public const string ClosedCasesPastRetention =
            "SELECT c.\"Id\" FROM \"Case\" c WHERE c.\"ClosedStatusId\" = 3 AND c.\"ClosedDate\" < @cutoff AND c.\"LegalHold\" IS DISTINCT FROM 1";

        public static string CaseHistory(string caseIdColumn = "p.\"CaseId\"")
        {
            return $"{caseIdColumn} IN ({ClosedCasesPastRetention})";
        }

        public static string NotHeldCase(string caseIdColumn)
        {
            return $"NOT EXISTS (SELECT 1 FROM \"Case\" hc WHERE hc.\"Id\" = {caseIdColumn} AND hc.\"LegalHold\" = 1)";
        }

        public static string NotHeldBusinessKey(string businessKeyColumn)
        {
            return
                $"NOT EXISTS (SELECT 1 FROM \"Case\" hc WHERE hc.\"LegalHold\" = 1 AND hc.\"Id\"::text = {businessKeyColumn})";
        }

        public const string RescreenRunBelowWatermark =
            "p.\"UpToImportId\" < (SELECT MAX(r.\"UpToImportId\") FROM \"SanctionRescreenRun\" r WHERE r.\"EndDate\" IS NOT NULL)";

        public const string SupersededDriftObservation =
            "EXISTS (SELECT 1 FROM \"ModelDriftObservation\" n WHERE n.\"EntityAnalysisModelId\" = p.\"EntityAnalysisModelId\" AND n.\"SourceId\" = p.\"SourceId\" AND n.\"ScoreName\" = p.\"ScoreName\" AND (n.\"ObservedDate\" > p.\"ObservedDate\" OR (n.\"ObservedDate\" = p.\"ObservedDate\" AND n.\"Id\" > p.\"Id\")))";

        public static string EvidentialConversation(string conversationIdColumn)
        {
            return
                $"(EXISTS (SELECT 1 FROM \"CaseNote\" en WHERE en.\"AskJoobyConversationId\" = {conversationIdColumn}) " +
                $"OR EXISTS (SELECT 1 FROM \"CaseAgentRun\" ea WHERE ea.\"AskJoobyConversationId\" = {conversationIdColumn}))";
        }

        public static string ConversationNotUnderHold(string conversationIdColumn)
        {
            return
                $"NOT EXISTS (SELECT 1 FROM \"CaseNote\" hn JOIN \"Case\" hnc ON hnc.\"Id\" = hn.\"CaseId\" WHERE hn.\"AskJoobyConversationId\" = {conversationIdColumn} AND hnc.\"LegalHold\" = 1) " +
                $"AND NOT EXISTS (SELECT 1 FROM \"CaseAgentRun\" ha JOIN \"Case\" hac ON hac.\"Id\" = ha.\"CaseId\" WHERE ha.\"AskJoobyConversationId\" = {conversationIdColumn} AND hac.\"LegalHold\" = 1)";
        }

        public static string TelemetryRows(string conversationIdColumn)
        {
            return $"NOT {EvidentialConversation(conversationIdColumn)}";
        }

        public static string EvidentialRows(string conversationIdColumn)
        {
            return
                $"{EvidentialConversation(conversationIdColumn)} AND {ConversationNotUnderHold(conversationIdColumn)}";
        }
    }
}