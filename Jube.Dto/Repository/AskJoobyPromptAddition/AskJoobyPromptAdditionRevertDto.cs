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
    public class AskJoobyPromptAdditionRevertDto
    {
        [Description("The version number whose content is to be restored.")]
        [Key(0)]
        public int Version { get; set; }

        [Description("Why the change is being reverted, up to 500 characters. Optional.")]
        [Key(1)]
        public string? ChangeNote { get; set; }

        [Description("The version the editor saw. When another change has been made since, the revert is refused. Optional.")]
        [Key(2)]
        public int? ExpectedVersion { get; set; }

        [Description("Numeric identifier of the tenant the change applies to; honoured for a landlord only, the caller's own tenant when omitted.")]
        [Key(3)]
        public int? TenantRegistryId { get; set; }
    }
}
