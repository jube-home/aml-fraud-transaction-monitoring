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

using System.Collections.Generic;
using Jube.Data.Query.GetAskJoobyGoldenRunFactsQuery.Models;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace Jube.Data.Query.GetAskJoobyGoldenRunFactsQuery
{
    public class GetAskJoobyGoldenRunFactsQueryDto
    {
        public List<GetAskJoobyGoldenRunFactsRunDto> Runs { get; set; } = [];

        public List<GetAskJoobyGoldenRunFactsToolCallDto> ToolCalls { get; set; } = [];

        public int ModelCalls { get; set; }

        public long InputTokens { get; set; }

        public long OutputTokens { get; set; }

        public long DurationMs { get; set; }

        public long FirstChunkMs { get; set; }

        public List<short> TurnEventKindIds { get; set; } = [];

        public GetAskJoobyGoldenRunFactsRoutingDto? FirstRouting { get; set; }
    }
}
