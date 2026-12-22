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

using Jube.Dto.Options;

namespace Jube.Service.Query.CaseSearch
{
    internal static class CaseSearchColumnCatalogue
    {
        private static readonly Dictionary<string, (string Sql, CaseSearchColumnKind Kind)> caseFields = new()
        {
            ["CaseKey"] = ("\"Case\".\"CaseKey\"", CaseSearchColumnKind.Text),
            ["CaseKeyValue"] = ("\"Case\".\"CaseKeyValue\"", CaseSearchColumnKind.Text),
            ["Id"] = ("\"Case\".\"Id\"", CaseSearchColumnKind.Number),
            ["Locked"] = ("\"Case\".\"Locked\"", CaseSearchColumnKind.YesNo),
            ["LockedUser"] = ("\"Case\".\"LockedUser\"", CaseSearchColumnKind.Text),
            ["LockedDate"] = ("\"Case\".\"LockedDate\"", CaseSearchColumnKind.Date),
            ["ClosedStatusId"] = ("\"Case\".\"ClosedStatusId\"", CaseSearchColumnKind.ClosedStatus),
            ["ClosedDate"] = ("\"Case\".\"ClosedDate\"", CaseSearchColumnKind.Date),
            ["ClosedUser"] = ("\"Case\".\"ClosedUser\"", CaseSearchColumnKind.Text),
            ["CreatedDate"] = ("\"Case\".\"CreatedDate\"", CaseSearchColumnKind.Date),
            ["Diary"] = ("\"Case\".\"Diary\"", CaseSearchColumnKind.YesNo),
            ["DiaryDate"] = ("\"Case\".\"DiaryDate\"", CaseSearchColumnKind.Date),
            ["DiaryTypeId"] = ("\"Case\".\"DiaryTypeId\"", CaseSearchColumnKind.DiaryType),
            ["CaseWorkflowStatus"] = ("\"CaseWorkflowStatus\".\"Name\"", CaseSearchColumnKind.Text),
            ["Priority"] = ("\"CaseWorkflowStatus\".\"Priority\"", CaseSearchColumnKind.Priority),
            ["Rating"] = ("\"Case\".\"Rating\"", CaseSearchColumnKind.Number)
        };

        private static readonly HashSet<string> flowFields =
            ["CaseKey", "CaseKeyValue", "Id", "CaseWorkflowStatus", "Locked", "LockedUser"];

        public static bool TryCaseField(string id, out string sql, out CaseSearchColumnKind kind)
        {
            if (caseFields.TryGetValue(id, out var found))
            {
                sql = found.Sql;
                kind = found.Kind;

                return true;
            }

            sql = string.Empty;
            kind = CaseSearchColumnKind.Text;

            return false;
        }

        public static bool RepeatsFlowColumn(string id) => flowFields.Contains(id);

        public static CaseSearchColumnKind KindOfCompletion(string? jQueryBuilderDataType) =>
            jQueryBuilderDataType switch
            {
                "integer" or "double" => CaseSearchColumnKind.Number,
                "datetime" => CaseSearchColumnKind.Date,
                "boolean" => CaseSearchColumnKind.YesNo,
                _ => CaseSearchColumnKind.Text
            };
    }
}