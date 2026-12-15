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

namespace Jube.Dto.Repository.ProcessTask
{
    [MessagePackObject]
    public class ProcessTaskReassignDto
    {
        [Description(
            "The person to hand the task to. They must be in the tenant, hold the permission to complete process tasks and the permissions the process needs, and their role must be one the task is offered to.")]
        [Key(0)]
        public string User { get; set; } = string.Empty;

        [Description("Why the task is being handed over, 1 to 1000 characters. It is written to the audit log.")]
        [Key(1)]
        public string Reason { get; set; } = string.Empty;
    }
}