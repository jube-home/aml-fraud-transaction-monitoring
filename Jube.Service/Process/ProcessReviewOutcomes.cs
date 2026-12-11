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

using Jube.Data.Poco;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;

namespace Jube.Service.Process
{
    public static class ProcessReviewOutcomes
    {
        public static readonly IReadOnlyList<string> RejectingWords = ["reject", "rejected"];

        public static HashSet<string> Rejecters(IReadOnlyList<ProcessTaskCompletion> completions,
            IReadOnlyDictionary<string, ProcessVariable> variables, StringComparer comparer)
        {
            var rejecters = new HashSet<string>(comparer);

            foreach (var latest in completions.OrderBy(o => o.Id).GroupBy(g => g.CompletedUser, comparer)
                         .Select(s => s.Last()))
            {
                if (latest.TaskDefinitionKey is not null
                    && variables.TryGetValue(ProcessVariableNames.Prefix(latest.TaskDefinitionKey, "outcome"),
                        out var outcome)
                    && outcome.Raw is { } word
                    && RejectingWords.Contains(word.Trim(), StringComparer.OrdinalIgnoreCase))
                {
                    rejecters.Add(latest.CompletedUser);
                }
            }

            return rejecters;
        }
    }
}
