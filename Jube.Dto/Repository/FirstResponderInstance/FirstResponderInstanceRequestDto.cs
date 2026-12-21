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

namespace Jube.Dto.Repository.FirstResponderInstance
{
    [Description("A request to run the first responder report over a window of time.")]
    [MessagePackObject]
    public class FirstResponderInstanceRequestDto
    {
        [Description(
            "The start of the window the checks read, in UTC. Defaults to 15 minutes before WindowToDate. No earlier than 7 days ago.")]
        [Key(0)]
        public DateTime? WindowFromDate { get; set; }

        [Description(
            "The end of the window the checks read, in UTC. Defaults to now. After WindowFromDate by at least a minute and at most 24 hours, and not in the future.")]
        [Key(1)]
        public DateTime? WindowToDate { get; set; }

        [Description(
            "The start of the contrast window, in UTC: the period the same checks are also evaluated over, so that each match shows what its value was then. Defaults, with ContrastToDate, to the period of the same length immediately before the window.")]
        [Key(2)]
        public DateTime? ContrastFromDate { get; set; }

        [Description(
            "The end of the contrast window, in UTC. After ContrastFromDate by at least a minute and at most 24 hours, and not in the future.")]
        [Key(3)]
        public DateTime? ContrastToDate { get; set; }
    }
}