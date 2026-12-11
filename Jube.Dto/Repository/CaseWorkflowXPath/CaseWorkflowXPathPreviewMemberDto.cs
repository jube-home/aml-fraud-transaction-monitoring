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

namespace Jube.Dto.Repository.CaseWorkflowXPath
{
    [MessagePackObject]
    public class CaseWorkflowXPathPreviewMemberDto
    {
        [Description("Guid of the source field.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("Member id of the source field.")]
        [Key(1)]
        public int MemberId { get; set; }

        [Description("The member name.")]
        [Key(2)]
        public string? MemberName { get; set; }

        [Description("The path the value is read from in the archived document.")]
        [Key(3)]
        public string? Path { get; set; }

        [Description("The field data type: 1 String, 2 Integer, 3 Float, 4 Date, 5 Boolean, 6 Latitude, 7 Longitude.")]
        [Key(4)]
        public int DataTypeId { get; set; }

        [Description("How many of the transactions read carry a value for this member.")]
        [Key(5)]
        public int Coverage { get; set; }

        [Description("Up to five distinct values, newest first. Empty when the field is encrypted.")]
        [Key(6)]
        public List<string> Samples { get; set; } = [];

        [Description("True when the field is encrypted, so no values are returned.")]
        [Key(7)]
        public bool Masked { get; set; }
    }
}
