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
    public class ProcessDefinitionGuardFindingDto
    {
        [Description("Short code naming the rule the document broke, for example ExpressionNotAllowed.")]
        [Key(0)]
        public string Code { get; set; } = string.Empty;

        [Description("What was wrong and what is permitted instead.")]
        [Key(1)]
        public string Message { get; set; } = string.Empty;

        [Description("1-based line of the offending element, when the guard could place it.")]
        [Key(2)]
        public int? Line { get; set; }

        [Description("1-based column of the offending element, when the guard could place it.")]
        [Key(3)]
        public int? Column { get; set; }

        [Description(
            "True when the finding is a warning that does not stop the document being stored or submitted, but may stop it being approved. Read-only.")]
        [Key(4)]
        public bool IsWarning { get; set; }
    }
}