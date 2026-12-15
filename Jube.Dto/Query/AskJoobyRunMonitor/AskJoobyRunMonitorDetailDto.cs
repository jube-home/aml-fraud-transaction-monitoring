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
using Jube.Dto.AskJoobyConversation;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorDetailDto
    {
        [Description("The run as the list shows it.")]
        [Key(0)]
        public AskJoobyRunMonitorRowDto Summary { get; set; } = new();

        [Description("True when the caller holds the permission to see full payloads.")]
        [Key(1)]
        public bool CanControl { get; set; }

        [Description(
            "The most characters of a tool payload returned when the caller cannot see full payloads. Tasks and results are cut to 200.")]
        [Key(2)]
        public int PayloadLimit { get; set; }

        [Description("The main agent run and every specialist run, root first, then in start order.")]
        [Key(3)]
        public List<AskJoobyRunMonitorNodeDto> Nodes { get; set; } = [];

        [Description("Every tool call of the run, in time order.")]
        [Key(4)]
        public List<AskJoobyRunMonitorToolCallDto> ToolCalls { get; set; } = [];

        [Description("Every model call of the run, in time order.")]
        [Key(5)]
        public List<AskJoobyRunMonitorModelCallDto> ModelCalls { get; set; } = [];

        [Description("Each health finding with the run it concerns.")]
        [Key(6)]
        public List<AskJoobyRunMonitorHealthFindingDto> Findings { get; set; } = [];

        [Description("Guard rejections on the conversation while the run was running.")]
        [Key(7)]
        public List<AskJoobyRunMonitorGuardRejectionDto> GuardRejections { get; set; } = [];

        [Description("The plan and what the run did against it, rebuilt from the recorded tool calls and runs.")]
        [Key(8)]
        public AskJoobyRunMonitorPathDto Path { get; set; } = new();

        [Description("What was done to the run from outside while it ran, in order: stops, steers and wrap ups.")]
        [Key(9)]
        public List<AskJoobyRunMonitorEventDto> Events { get; set; } = [];

        [Description(
            "How well the run is going, or went, with the reasons and how much of each limit it used. The same grade the chat shows.")]
        [Key(10)]
        public AskJoobyTurnHealthDto TurnHealth { get; set; } = new();
    }
}