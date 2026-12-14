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
    public class ProcessInstanceVariableDto
    {
        [Description("The variable name. Read-only.")]
        [Key(0)]
        public string Name { get; set; } = string.Empty;

        [Description(
            "The type of the value as an integer: 1 Text, 2 Integer, 3 Decimal, 4 Boolean, 5 Json, 6 Null. Read-only.")]
        [Key(1)]
        public int TypeId { get; set; }

        [Description("The value as text, shortened when long. Read-only.")]
        [Key(2)]
        public string? Value { get; set; }
    }
}