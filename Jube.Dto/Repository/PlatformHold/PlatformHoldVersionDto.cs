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
    [Description("One change made to the platform hold switch.")]
    [MessagePackObject]
    public class PlatformHoldVersionDto
    {
        [Description("True when the change held the platform, false when it released it.")]
        [Key(0)]
        public bool Held { get; set; }

        [Description("The reason given with the change.")]
        [Key(1)]
        public string Reason { get; set; } = string.Empty;

        [Description("The number of the change.")]
        [Key(2)]
        public int Version { get; set; }

        [Description("When the change was made, in UTC.")]
        [Key(3)]
        public DateTime CreatedDate { get; set; }

        [Description("The user who made the change.")]
        [Key(4)]
        public string CreatedUser { get; set; } = string.Empty;
    }
}