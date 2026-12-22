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

namespace Jube.Dto.Query.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorControlResultDto
    {
        [Description("The run the request was for.")]
        [Key(0)]
        public int RootRunId { get; set; }

        [Description(
            "Accepted when the request was queued for the node running the run, Forced when it was a second stop, or AlreadyFinished when the run was no longer live and nothing was done.")]
        [Key(1)]
        public string Outcome { get; set; } = string.Empty;

        [Description(
            "The state the run was in when the request was made as an integer: 1 Live, 2 Completed, 3 WrappedUp, 4 Stopped, 5 Failed, 6 Abandoned.")]
        [Key(2)]
        public int StateId { get; set; }

        [Description("The name of the reason the run stopped, when it has stopped.")]
        [Key(3)]
        public string? StopReason { get; set; }
    }
}