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

namespace Jube.Dto.Repository.PlatformHold
{
    [Description("What one node reports about the platform hold.")]
    [MessagePackObject]
    public class PlatformHoldNodeDto
    {
        [Description("The host name of the node.")]
        [Key(0)]
        public string Instance { get; set; } = string.Empty;

        [Description(
            "When the node last wrote its report, in UTC. A node writes when its report changes and otherwise every thirty seconds.")]
        [Key(1)]
        public DateTime ReportedDate { get; set; }

        [Description("The version of the switch the node has applied.")]
        [Key(2)]
        public int AppliedVersion { get; set; }

        [Description("True when the node is itself holding.")]
        [Key(3)]
        public bool Held { get; set; }

        [Description("The number of transactions past the gate and being processed on the node.")]
        [Key(4)]
        public int InvokeInFlight { get; set; }

        [Description("The number of runs of background jobs in flight on the node.")]
        [Key(5)]
        public int JobsRunning { get; set; }

        [Description("The number of interactive requests being served by the node.")]
        [Key(6)]
        public int RequestsInFlight { get; set; }

        [Description(
            "True when the node is held and nothing is in flight on it, so it is safe to migrate a store underneath it.")]
        [Key(7)]
        public bool Quiesced { get; set; }

        [Description(
            "True when the node was stopped in an orderly way. A stopped node is ignored when deciding whether it is safe to migrate a store.")]
        [Key(8)]
        public bool Stopped { get; set; }

        [Description(
            "True when the node has not reported for more than two minutes, as the model synchronisation page allows a node, so it is taken to have crashed. A node that is not responding is ignored when deciding whether it is safe to migrate a store.")]
        [Key(9)]
        public bool NotResponding { get; set; }
    }
}