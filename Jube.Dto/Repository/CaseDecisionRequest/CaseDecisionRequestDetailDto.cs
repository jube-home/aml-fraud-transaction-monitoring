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
using Jube.Dto.Repository.ProcessInstance;
using MessagePack;
// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseDecisionRequest
{
    [MessagePackObject]
    public class CaseDecisionRequestDetailDto
    {
        [Description("The decision request. Read-only.")]
        [Key(0)]
        public CaseDecisionRequestDto Request { get; set; } = new();

        [Description("The key of the process deciding the request, or null when none was started. Read-only.")]
        [Key(1)]
        public string? DefinitionKey { get; set; }

        [Description("The version of that process. Read-only.")]
        [Key(2)]
        public int VersionNumber { get; set; }

        [Description("The BPMN diagram of the process, or null when none was started. Read-only.")]
        [Key(3)]
        public string? DiagramXml { get; set; }

        [Description("The steps the process instance has been through, from the engine. Empty when the engine cannot be reached. Read-only.")]
        [Key(4)]
        public List<ProcessActivityDto> Activities { get; set; } = [];

        [Description("False when the engine could not be asked, so the diagram shows no progress. Read-only.")]
        [Key(5)]
        public bool EngineReachable { get; set; }

        [Description("The people who completed tasks of the process, in order. Read-only.")]
        [Key(6)]
        public List<CaseDecisionReviewerDto> Reviewers { get; set; } = [];

        [Description("The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(7)]
        public string? DefinitionName { get; set; }
    }
}
