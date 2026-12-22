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
using Jube.Dto.Forms;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ModelApprovalProcess
{
    [FormEndpoint("ModelApprovalProcess")]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityGuid), ParentArea = "EntityAnalysisModel",
        NaturalKey = nameof(DefinitionKey))]
    [FormGroup("Approval", Order = 10)]
    [MessagePackObject]
    public class ModelApprovalProcessDto
    {
        [Description("Server-assigned identifier of the approval process. Read-only.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("The guid of the model whose changes the process approves.")]
        [Key(1)]
        public Guid EntityGuid { get; set; }

        [Description(
            "The BPMN process that takes the approval of changes to this model. Its latest version must be approved.")]
        [FormField(Group = "Approval", Order = 10, Label = "Process", Widget = "select")]
        [Lookup("/api/ModelApprovalProcess/Processes", TextField = "name", ValueField = "definitionKey")]
        [ListColumn(Order = 10, Title = "Process")]
        [Key(2)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("False switches the approval process off without removing it.")]
        [FormField(Group = "Approval", Order = 20, Widget = "switch")]
        [NewDefault(true)]
        [ListColumn(Order = 20, Title = "Enabled")]
        [Key(3)]
        public bool Enabled { get; set; } = true;

        [Description(
            "How many different people, other than the requester, must have completed a task of the process before its approve step acts, from 1 to 10. The diagram can ask for more and never fewer.")]
        [FormField(Group = "Approval", Order = 30, Label = "People who must complete a task", Widget = "number")]
        [NewDefault(1)]
        [ListColumn(Order = 30, Title = "People who must complete a task")]
        [Key(4)]
        public int RequiredApprovers { get; set; } = 1;

        [Description("Whether the ordinary Approve and Reject buttons still work beside the process.")]
        [FormField(Group = "Approval", Order = 40, Label = "Approve and Reject still work beside the process",
            Widget = "switch")]
        [NewDefault(true)]
        [Key(5)]
        public bool AllowOutside { get; set; } = true;

        [Description(
            "The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(6)]
        public string? DefinitionName { get; set; }
    }
}