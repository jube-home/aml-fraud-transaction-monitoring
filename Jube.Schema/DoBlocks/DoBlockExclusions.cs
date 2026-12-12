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

using Jube.Schema.DoBlocks.Models;

namespace Jube.Schema.DoBlocks
{
    public static class DoBlockExclusions
    {
        public static IReadOnlyList<DoBlockExclusion> All { get; } =
        [
            new(2026120212000000, 1331, 1, DoBlockExclusionReason.DateDependentPartitions,
                "Creates one GraphEdgeEvent_YYYYMM partition per month counted from the current date, so the children differ from one database to the next and are not part of the description; the parent and its partitioning are.",
                "GraphEdgeEvent")
        ];
    }
}
