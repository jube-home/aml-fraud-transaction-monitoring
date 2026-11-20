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

namespace Jube.Dto.AskJoobyConversation
{
    [MessagePackObject]
    public class AskJoobyTurnHealthMeterDto
    {
        [Description("ModelCalls, ToolCalls, RagSearches, Delegations, Depth, Tokens or Elapsed.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("How much of it the turn has used so far. Elapsed is in seconds.")]
        [Key(1)]
        public long Used { get; set; }

        [Description("The limit it is measured against, or 0 when there is none.")]
        [Key(2)]
        public long Limit { get; set; }

        [Description("Used as a whole percent of the limit, or 0 when there is no limit.")]
        [Key(3)]
        public int Percent { get; set; }
    }
}
