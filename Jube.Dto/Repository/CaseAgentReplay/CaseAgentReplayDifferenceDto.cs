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

namespace Jube.Dto.Repository.CaseAgentReplay
{
    [Description("One case two replays both scored and answered differently.")]
    [MessagePackObject]
    public class CaseAgentReplayDifferenceDto
    {
        [Description("The closed case.")]
        [Key(0)]
        public int CaseId { get; set; }

        [Description("The key name of the case.")]
        [Key(1)]
        public string? CaseKey { get; set; }

        [Description("The key value of the case.")]
        [Key(2)]
        public string? CaseKeyValue { get; set; }

        [Description("The outcome people reached: 1 Confirmed, 2 Not confirmed.")]
        [Key(3)]
        public int HumanOutcomeId { get; set; }

        [Description("What the first replay recommended: 1 Confirmed, 2 Not confirmed, 0 inconclusive.")]
        [Key(4)]
        public int FirstOutcomeId { get; set; }

        [Description("What the second replay recommended: 1 Confirmed, 2 Not confirmed, 0 inconclusive.")]
        [Key(5)]
        public int SecondOutcomeId { get; set; }

        [Description("The result of the first replay, to open it.")]
        [Key(6)]
        public long FirstResultId { get; set; }

        [Description("The result of the second replay, to open it.")]
        [Key(7)]
        public long SecondResultId { get; set; }
    }
}