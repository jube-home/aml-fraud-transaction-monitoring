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
    [Description("Two replays over the cases they have in common.")]
    [MessagePackObject]
    public class CaseAgentReplayComparisonDto
    {
        [Description("The first replay.")] [Key(0)] public CaseAgentReplayDto? First { get; set; }

        [Description("The second replay.")] [Key(1)] public CaseAgentReplayDto? Second { get; set; }

        [Description("How many cases both replayed and scored.")]
        [Key(2)]
        public int CommonCases { get; set; }

        [Description("Of those, how many each answered the same.")]
        [Key(3)]
        public int SameRecommendation { get; set; }

        [Description("Of the common cases, how many the first matched the human outcome on.")]
        [Key(4)]
        public int FirstAgreed { get; set; }

        [Description("Of the common cases, how many the second matched the human outcome on.")]
        [Key(5)]
        public int SecondAgreed { get; set; }

        [Description("The cases the two answered differently, limited to those the caller can access.")]
        [Key(6)]
        public List<CaseAgentReplayDifferenceDto> Differences { get; set; } = [];
    }
}
