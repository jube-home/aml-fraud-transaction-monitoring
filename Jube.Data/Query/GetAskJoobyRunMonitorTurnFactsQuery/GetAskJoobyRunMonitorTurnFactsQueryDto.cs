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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

using System;
using System.Collections.Generic;
using MessagePack;
using Jube.Data.Query.Models;

namespace Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery
{
    [MessagePackObject]
    public sealed class GetAskJoobyRunMonitorTurnFactsQueryDto
    {
        [Key(0)]
        public List<GetAskJoobyRunMonitorTurnFactsQueryRunDto> Runs { get; set; } = [];

        [Key(1)]
        public List<AskJoobyRunMonitorTurnToolCallDto> ToolCalls { get; set; } = [];

        [Key(2)]
        public List<GetAskJoobyRunMonitorTurnFactsQueryModelCallDto> ModelCalls { get; set; } = [];

        [Key(3)]
        public List<GetAskJoobyRunMonitorTurnFactsQueryCostDto> Costs { get; set; } = [];

        [Key(4)]
        public List<GetAskJoobyRunMonitorTurnFactsQueryRoutingDto> Routings { get; set; } = [];

        [Key(5)]
        public List<GetAskJoobyRunMonitorTurnFactsQueryGuardRejectionDto> GuardRejections { get; set; } = [];

        [Key(6)]
        public List<GetAskJoobyRunMonitorTurnFactsQueryEventDto> Events { get; set; } = [];
    }
}
