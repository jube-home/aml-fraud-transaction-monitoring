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

namespace Jube.Dto.Repository.CaseReport
{
    [Description("One problem the report engine found: where it is and what is wrong.")]
    [MessagePackObject]
    public class CaseReportIssueDto
    {
        [Description("1 Profile, 2 Mapping (a data path), 3 Schema (an element path).")]
        [Key(0)]
        public int Stage { get; set; }

        [Description("A stable code such as MissingRequired or SchemaViolation.")]
        [Key(1)]
        public string Code { get; set; } = string.Empty;

        [Description("A plain explanation.")]
        [Key(2)]
        public string Message { get; set; } = string.Empty;

        [Description("The data path (Mapping) or element path (Schema).")]
        [Key(3)]
        public string? Path { get; set; }

        [Description("The line, when known.")]
        [Key(4)]
        public int? Line { get; set; }

        [Description("The position in the line, when known.")]
        [Key(5)]
        public int? Position { get; set; }
    }
}
