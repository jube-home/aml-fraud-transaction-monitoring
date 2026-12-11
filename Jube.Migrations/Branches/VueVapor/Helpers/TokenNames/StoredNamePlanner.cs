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

using System;
using System.Collections.Generic;
using System.Linq;
using Jube.Data.Naming;
using Jube.Migrations.Branches.VueVapor.Helpers.TokenNames.Models;

namespace Jube.Migrations.Branches.VueVapor.Helpers.TokenNames
{
    public static class StoredNamePlanner
    {
        public static List<StoredNameRewrite> Plan(IReadOnlyList<StoredNameRow> rows, bool caseInsensitive,
            int? maxLength)
        {
            var comparer = caseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var plan = new List<StoredNameRewrite>();

            foreach (var scope in rows.GroupBy(row => row.Scope?.ToString() ?? string.Empty))
            {
                var taken = new HashSet<string>(
                    scope.Where(row => row.Live && TokenName.IsToken(row.Name)).Select(row => row.Name), comparer);

                foreach (var row in scope.Where(row => !string.IsNullOrEmpty(row.Name) && !TokenName.IsToken(row.Name))
                             .OrderBy(row => row.Id))
                {
                    var token = TokenName.Escape(row.Name);

                    if (token.Length == 0 || (maxLength is { } limit && token.Length > limit))
                    {
                        continue;
                    }

                    if (!row.Live)
                    {
                        plan.Add(new StoredNameRewrite(row.Id, token, false));
                        continue;
                    }

                    if (taken.Add(token))
                    {
                        plan.Add(new StoredNameRewrite(row.Id, token, false));
                        continue;
                    }

                    var candidate = Candidate(token, row.Id, 0, maxLength);

                    for (var attempt = 1; !taken.Add(candidate); attempt++)
                    {
                        candidate = Candidate(token, row.Id, attempt, maxLength);
                    }

                    plan.Add(new StoredNameRewrite(row.Id, candidate, true));
                }
            }

            return plan;
        }

        private static string Candidate(string token, int id, int attempt, int? maxLength)
        {
            var suffix = "_" + TokenName.Escape("[dup " + id + (attempt == 0 ? string.Empty : "." + attempt) + "]");
            var head = maxLength is { } limit && token.Length + suffix.Length > limit
                ? token[..Math.Max(1, limit - suffix.Length)]
                : token;

            return head + suffix;
        }
    }
}
