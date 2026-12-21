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

namespace Jube.Dto.Query.FormModel
{
    [Description("How roles are allocated to a record of this type.")]
    [MessagePackObject]
    public class FormModelRolesDto
    {
        [Description("The route roles are assigned to and removed from, and read by the parent key.")]
        [Key(0)]
        public string Endpoint { get; set; } = string.Empty;

        [Description("The property of an assignment that holds the guid of the record the role is assigned to.")]
        [Key(1)]
        public string ParentKey { get; set; } = string.Empty;

        [Description("What allocating a role to a record of this type does.")]
        [Key(2)]
        public string Hint { get; set; } = string.Empty;
    }
}