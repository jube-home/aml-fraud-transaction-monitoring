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
    public class AskJoobyPromptAdditionVersionDto
    {
        [Description("The version number, which only ever increases for an addition.")]
        [Key(0)]
        public int Version { get; set; }

        [Description("What the change was, as an integer: 1 Set, 2 Delete, 3 Revert.")]
        [Key(1)]
        public int ActionId { get; set; }

        [Description("The scope the addition had after the change.")]
        [Key(2)]
        public string Scope { get; set; } = string.Empty;

        [Description("The guidance as it stood after the change.")]
        [Key(3)]
        public string? Body { get; set; }

        [Description("The Description as it stood after the change.")]
        [Key(4)]
        public string? Description { get; set; }

        [Description("Whether the addition was in force after the change.")]
        [Key(5)]
        public bool Active { get; set; }

        [Description("For a revert, the version whose content was restored.")]
        [Key(6)]
        public int? RevertedFromVersion { get; set; }

        [Description("The reason given for the change.")]
        [Key(7)]
        public string? ChangeNote { get; set; }

        [Description("Who made the change.")]
        [Key(8)]
        public string? CreatedUser { get; set; }

        [Description("When the change was made, in UTC.")]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }
    }
}
