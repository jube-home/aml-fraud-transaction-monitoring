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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.Graph
{
    [Description("A decision on a candidate: confirm it, reject it, or undo an earlier decision back to pending.")]
    [MessagePackObject]
    public class GraphEntityMatchDecideDto
    {
        [Description("The candidate's identifier. Required.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The decision: 2 Confirmed, 3 Rejected, 1 Pending (undo). Required.")]
        [Key(1)]
        public int DecisionId { get; set; }

        [Description("Optional reason, at most 500 characters.")]
        [Key(2)]
        public string? Note { get; set; }
    }
}