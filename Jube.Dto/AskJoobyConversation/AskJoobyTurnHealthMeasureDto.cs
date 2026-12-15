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
    public class AskJoobyTurnHealthMeasureDto
    {
        [Description(
            "EffortRagSearches, EffortToolCalls, EffortDelegations, EffortWastedCalls, EffortCallsAfterEvidence, EffortTokensPerEvidence or EffortSpawnsOverPlan.")]
        [Key(0)]
        public string Code { get; set; } = string.Empty;

        [Description("What the run has used of this measure so far.")]
        [Key(1)]
        public long Value { get; set; }

        [Description("The value at which this measure is graded Heavy; zero when the measure is switched off.")]
        [Key(2)]
        public long Heavy { get; set; }

        [Description("Proportionate, Heavy or Extreme, for this measure alone.")]
        [Key(3)]
        public string Grade { get; set; } = "Proportionate";
    }
}