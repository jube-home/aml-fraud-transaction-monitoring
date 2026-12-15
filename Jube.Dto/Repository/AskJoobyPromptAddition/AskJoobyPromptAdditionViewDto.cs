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
    public class AskJoobyPromptAdditionViewDto
    {
        [Description("The identifier of the addition.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("Where the addition is rendered: All, the system name of one agent, Narrative or Triage.")]
        [Key(1)]
        public string Scope { get; set; } = string.Empty;

        [Description("The guidance added to the prompt, as plain text addressed to the model.")]
        [Key(2)]
        public string Body { get; set; } = string.Empty;

        [Description(
            "Optional free text describing what the addition is for and why it was added, up to 500 characters. Never sent to the model.")]
        [Key(3)]
        public string? Description { get; set; }

        [Description("True while the addition is rendered into prompts.")]
        [Key(4)]
        public bool Active { get; set; }

        [Description(
            "The version of the addition, which a change must quote so two edits cannot overwrite each other.")]
        [Key(5)]
        public int Version { get; set; }

        [Description("Who first saved the addition.")]
        [Key(6)]
        public string? CreatedUser { get; set; }

        [Description("When the addition was first saved, in UTC.")]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Description("Who last changed the addition.")]
        [Key(8)]
        public string? UpdatedUser { get; set; }

        [Description("When the addition was last changed, in UTC.")]
        [Key(9)]
        public DateTime? UpdatedDate { get; set; }
    }
}