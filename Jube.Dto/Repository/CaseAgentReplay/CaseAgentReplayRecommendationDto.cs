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
    [Description("One operational recommendation drawn from the figures of a replay.")]
    [MessagePackObject]
    public class CaseAgentReplayRecommendationDto
    {
        [Description(
            "1 Too few cases were scored, 2 Too many answers were unusable, 3 Risk was missed, 4 Too many cases were over-escalated, 5 Too many cases were inconclusive, 6 Agreement is low, 7 Within every threshold, 8 Disagreements are waiting for an audit, 9 The audit sided with the agent.")]
        [Key(0)]
        public int RecommendationId { get; set; }

        [Description("How many cases the recommendation rests on.")]
        [Key(1)]
        public int Cases { get; set; }

        [Description(
            "The measured figure, a rate between 0 and 1 except for recommendation 1 where it is a count; empty for 8 and 9.")]
        [Key(2)]
        public double? Value { get; set; }

        [Description("The threshold the figure was held against, set by an Environment Variable; empty for 8 and 9.")]
        [Key(3)]
        public double? Threshold { get; set; }
    }
}