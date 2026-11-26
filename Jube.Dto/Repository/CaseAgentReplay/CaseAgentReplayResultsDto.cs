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
using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseAgentReplay
{
    [Description("A replay with every result the caller may see.")]
    [MessagePackObject]
    public class CaseAgentReplayResultsDto
    {
        [Description("The replay and its figures.")] [Key(0)] public CaseAgentReplayDto? Replay { get; set; }

        [Description("The results, one per case, in case order.")]
        [Key(1)]
        public List<CaseAgentReplayResultDto> Results { get; set; } = [];

        [Description("How many results are left out because their Case Workflow is not one the caller can access.")]
        [Key(2)]
        public int Withheld { get; set; }
    }
}
