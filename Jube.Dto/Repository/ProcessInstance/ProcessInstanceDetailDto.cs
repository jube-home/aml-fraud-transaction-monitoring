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

namespace Jube.Dto.Repository.ProcessInstance
{
    [MessagePackObject]
    public class ProcessInstanceDetailDto
    {
        [Description("The instance record. Read-only.")]
        [Key(0)]
        public ProcessInstanceDto Instance { get; set; } = new();

        [Description("The BPMN document of the version the instance runs, for drawing. Read-only.")]
        [Key(1)]
        public string? DiagramXml { get; set; }

        [Description("The version number of that document. Read-only.")]
        [Key(2)]
        public int VersionNumber { get; set; }

        [Description("Activities in the order they ran. Empty when the engine could not be asked. Read-only.")]
        [Key(3)]
        public List<ProcessInstanceActivityDto> Activities { get; set; } = [];

        [Description("Incidents, open and resolved. Read-only.")]
        [Key(4)]
        public List<ProcessInstanceIncidentDto> Incidents { get; set; } = [];

        [Description("Jube step ledger rows for this instance. Read-only.")]
        [Key(5)]
        public List<ProcessInstanceStepDto> Steps { get; set; } = [];

        [Description("Instance variables, without Jube bookkeeping names. Read-only.")]
        [Key(6)]
        public List<ProcessInstanceVariableDto> Variables { get; set; } = [];

        [Description("False when the engine could not be reached, so the engine-sourced parts are missing. Read-only.")]
        [Key(7)]
        public bool EngineReachable { get; set; } = true;
    }
}