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

using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Jube.Test.DefaultTemplates.Process.Support
{
    internal static class DefaultProcessTemplateSql
    {
        public const string Quote = "$jube_default_process$";

        public static string Render(IReadOnlyList<DefaultProcessTemplateRow> rows)
        {
            var text = new StringBuilder();

            foreach (var row in rows)
            {
                text.Append(
                    "INSERT INTO \"DefaultProcessDefinition\" (\"Guid\", \"Key\", \"KindId\", \"ProcessTypeId\", \"Name\", \"Description\", \"Content\", \"ContentHash\", \"GuardVersion\", \"HistoryTimeToLiveDays\", \"TopicsJson\", \"CalledKeysJson\", \"DecisionKeysJson\", \"RunAsUser\", \"SortOrder\", \"CreatedDate\", \"CreatedUser\", \"Deleted\")\n");
                text.Append("VALUES (");
                text.Append(Literal(row.Guid.ToString())).Append(", ");
                text.Append(Literal(row.Key)).Append(", ");
                text.Append(row.KindId.ToString(CultureInfo.InvariantCulture)).Append(", ");
                text.Append(row.ProcessTypeId?.ToString(CultureInfo.InvariantCulture) ?? "NULL").Append(", ");
                text.Append(Literal(row.Name)).Append(", ");
                text.Append(Literal(row.Description)).Append(", ");
                text.Append(Quote).Append(row.Content).Append(Quote).Append(", ");
                text.Append(Literal(row.ContentHash)).Append(", ");
                text.Append(row.GuardVersion.ToString(CultureInfo.InvariantCulture)).Append(", ");
                text.Append(row.HistoryTimeToLiveDays?.ToString(CultureInfo.InvariantCulture) ?? "NULL").Append(", ");
                text.Append(Literal(row.TopicsJson)).Append(", ");
                text.Append(Literal(row.CalledKeysJson)).Append(", ");
                text.Append(Literal(row.DecisionKeysJson)).Append(", ");
                text.Append(row.RunAsUser is null ? "NULL" : Literal(row.RunAsUser)).Append(", ");
                text.Append(row.SortOrder.ToString(CultureInfo.InvariantCulture));
                text.Append(", now() at time zone 'utc', 'Administrator', 0)\n");
                text.Append("ON CONFLICT (\"KindId\", \"Key\") DO NOTHING;\n\n");
            }

            return text.ToString();
        }

        private static string Literal(string value)
        {
            return "'" + value.Replace("'", "''") + "'";
        }
    }
}