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
    public class AskJoobyTurnHealthDto
    {
        [Description(
            "OnTrack, Watching or OffTrack: how well the run is going, graded by code from its own facts with no model call. It only informs and never stops or steers a run.")]
        [Key(0)]
        public string Level { get; set; } = "OnTrack";

        [Description(
            "Proportionate, Heavy or Extreme: how much documentation search, tool use and delegation the run has used for what it has found. A run can reach the right answer and still be Extreme.")]
        [Key(1)]
        public string Effort { get; set; } = "Proportionate";

        [Description("Continue, AnswerNow, Narrow or StopDelegating: the one thing worth doing next.")]
        [Key(2)]
        public string Advice { get; set; } = "Continue";

        [Description("One plain English line stating the level, the effort and the advice.")]
        [Key(3)]
        public string Summary { get; set; } = string.Empty;

        [Description("Why the run is not simply On track, most serious first. Empty when it is.")]
        [Key(4)]
        public List<AskJoobyTurnHealthReasonDto> Reasons { get; set; } = [];

        [Description("How much of each limit the run has used.")]
        [Key(5)]
        public List<AskJoobyTurnHealthMeterDto> Meters { get; set; } = [];

        [Description(
            "The worst level the run reached at any point while it ran, or the same as Level when it is not known.")]
        [Key(6)]
        public string PeakLevel { get; set; } = "OnTrack";

        [Description(
            "The heaviest effort the run reached at any point while it ran, or the same as Effort when it is not known.")]
        [Key(7)]
        public string PeakEffort { get; set; } = "Proportionate";

        [Description(
            "Every effort measure with what the run used and the value at which it is graded Heavy, whether or not it was reached.")]
        [Key(8)]
        public List<AskJoobyTurnHealthMeasureDto> Measures { get; set; } = [];
    }
}