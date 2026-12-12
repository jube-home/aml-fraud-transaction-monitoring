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
    [Description("The platform hold switch with what every node reports about it.")]
    [MessagePackObject]
    public class PlatformHoldDto
    {
        [Description("True while the platform is held: the transaction flow and every looping task wait.")]
        [Key(0)]
        public bool Held { get; set; }

        [Description("Why the platform was held. Kept when the hold is released.")]
        [Key(1)]
        public string Reason { get; set; } = string.Empty;

        [Description(
            "The number of the latest change to the switch. Send it back when changing the switch so that two landlords cannot save over each other.")]
        [Key(2)]
        public int Version { get; set; }

        [Description("When the switch was last changed, in UTC.")]
        [Key(3)]
        public DateTime? UpdatedDate { get; set; }

        [Description("The user who last changed the switch.")]
        [Key(4)]
        public string UpdatedUser { get; set; } = string.Empty;

        [Description("What each node reports: whether it has applied the hold and whether it is quiesced.")]
        [Key(5)]
        public List<PlatformHoldNodeDto> Nodes { get; set; } = [];
    }
}