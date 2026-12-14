/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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

namespace Jube.Dto.Repository.ProcessMonitoring
{
    [MessagePackObject]
    public class ProcessMonitoringStepSummaryDto
    {
        [Description("Steps completed in the last 24 hours. Read-only.")]
        [Key(0)]
        public int Completed { get; set; }

        [Description("Steps that ended in a modelled error in the last 24 hours. Read-only.")]
        [Key(1)]
        public int ModelledErrors { get; set; }

        [Description("Steps that failed in the last 24 hours. Read-only.")]
        [Key(2)]
        public int Failed { get; set; }

        [Description("Steps still running. Read-only.")]
        [Key(3)]
        public int Running { get; set; }

        [Description("Finished steps the engine has not yet been told about. Read-only.")]
        [Key(4)]
        public int Unacknowledged { get; set; }
    }
}