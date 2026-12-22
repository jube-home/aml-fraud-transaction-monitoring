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

namespace Jube.Dto.Repository.ProcessDefinition
{
    [MessagePackObject]
    public class ProcessDefinitionVersionDto
    {
        [Description("Server-assigned identifier of the version. Read-only.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("Identifier of the definition the version belongs to. Read-only.")]
        [Key(1)]
        public int ProcessDefinitionId { get; set; }

        [Description("The process or decision id. Read-only.")]
        [Key(2)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("1 for a BPMN process, 2 for a DMN decision table. Read-only.")]
        [Key(3)]
        public int Kind { get; set; }

        [Description("The version number within the definition, starting at 1. Read-only.")]
        [Key(4)]
        public int VersionNumber { get; set; }

        [Description("1 draft, 2 pending approval, 3 approved and deployed, 4 rejected, 5 deleted, 6 superseded. " +
                     "Read-only.")]
        [Key(5)]
        public int Status { get; set; }

        [Description("SHA-256 of the stored document as lower case hex. Read-only.")]
        [Key(6)]
        public string ContentHash { get; set; } = string.Empty;

        [Description("The deployment guard version that accepted the document. Read-only.")]
        [Key(7)]
        public int GuardVersion { get; set; }

        [Description("How many days the engine keeps the history of this definition's instances. Read-only.")]
        [Key(8)]
        public int? HistoryTimeToLiveDays { get; set; }

        [Description("The external task topics the document uses. Read-only.")]
        [Key(9)]
        public List<string> Topics { get; set; } = [];

        [Description("Keys of the processes this one calls. Read-only.")]
        [Key(10)]
        public List<string> CalledDefinitionKeys { get; set; } = [];

        [Description("Keys of the decisions this one evaluates. Read-only.")]
        [Key(11)]
        public List<string> DecisionKeys { get; set; } = [];

        [Description("The Jube user the process's service tasks run as, fixed at submission. Null for a decision " +
                     "table or before submission. Read-only.")]
        [Key(12)]
        public string? RunAsUser { get; set; }

        [Description("Permission ids a user must all hold to start the process or see its instances. Read-only.")]
        [Key(13)]
        public List<int> RequiredPermissions { get; set; } = [];

        [Description("User who submitted the version for approval. Read-only.")]
        [Key(14)]
        public string? SubmittedUser { get; set; }

        [Description("When the version was submitted for approval. Read-only.")]
        [Key(15)]
        public DateTime? SubmittedDate { get; set; }

        [Description("User who approved or rejected the version. Read-only.")]
        [Key(16)]
        public string? DecidedUser { get; set; }

        [Description("When the version was approved or rejected. Read-only.")]
        [Key(17)]
        public DateTime? DecidedDate { get; set; }

        [Description("The reason given for a rejection. Read-only.")]
        [Key(18)]
        public string? DecisionReason { get; set; }

        [Description("The engine's id for the deployment made at approval. Read-only.")]
        [Key(19)]
        public string? DeploymentId { get; set; }

        [Description("The engine's id for the deployed definition. Read-only.")]
        [Key(20)]
        public string? EngineDefinitionId { get; set; }

        [Description("When the version was deployed. Read-only.")]
        [Key(21)]
        public DateTime? DeployedDate { get; set; }

        [Description("User who uploaded the version. Read-only.")]
        [Key(22)]
        public string? CreatedUser { get; set; }

        [Description("When the version was uploaded. Read-only.")]
        [Key(23)]
        public DateTime? CreatedDate { get; set; }

        [Description("The document itself. Sent only when a single version is fetched. Read-only.")]
        [Key(24)]
        public string? Content { get; set; }

        [Description(
            "Warnings the guard raised about the document, such as a user task that does not say what the person must do. A warning does not stop upload or submission, but approval is refused while a user task lacks instruction. Read-only.")]
        [Key(25)]
        public List<ProcessDefinitionGuardFindingDto> Warnings { get; set; } = [];
    }
}