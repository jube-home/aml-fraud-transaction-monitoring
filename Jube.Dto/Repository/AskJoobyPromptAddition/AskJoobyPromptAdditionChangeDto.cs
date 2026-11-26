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

namespace Jube.Dto.Repository.AskJoobyPromptAddition
{
    [MessagePackObject]
    public class AskJoobyPromptAdditionChangeDto
    {
        [Description("Where the addition is rendered: All, the system name of one agent, Narrative or Triage.")]
        [Key(0)]
        public string? Scope { get; set; }

        [Description("The guidance to add to the prompt, as plain text addressed to the model, up to 2000 characters.")]
        [Key(1)]
        public string? Body { get; set; }

        [Description("Optional free text describing what the addition is for, up to 500 characters. Never sent to the model.")]
        [Key(2)]
        public string? Description { get; set; }

        [Description("True to render the addition into prompts, false to keep it but not use it.")]
        [Key(3)]
        public bool Active { get; set; } = true;

        [Description("Why the change is being made, up to 500 characters. Optional.")]
        [Key(4)]
        public string? ChangeNote { get; set; }

        [Description("The version the editor saw. When another change has been made since, the save is refused so nothing is overwritten unseen. Optional.")]
        [Key(5)]
        public int? ExpectedVersion { get; set; }

        [Description("Numeric identifier of the tenant the change applies to; honoured for a landlord only, the caller's own tenant when omitted.")]
        [Key(6)]
        public int? TenantRegistryId { get; set; }
    }
}
