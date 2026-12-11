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

using Jube.Data.Query.GetModelGovernanceOverdueCountsQuery;

namespace Jube.Service.Query.ModelGovernance
{
    public static class ModelGovernanceReviewRecipients
    {
        public static Dictionary<string, int> Resolve(IEnumerable<GetModelGovernanceOverdueCountsQueryDto> overdue,
            IReadOnlyCollection<string> holders)
        {
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in overdue)
            {
                var owner = holders.FirstOrDefault(holder =>
                    string.Equals(holder, row.OwnerUser, StringComparison.OrdinalIgnoreCase));

                foreach (var recipient in owner == null ? holders : [owner])
                {
                    counts[recipient] = counts.GetValueOrDefault(recipient) + row.Overdue;
                }
            }

            return counts;
        }
    }
}
