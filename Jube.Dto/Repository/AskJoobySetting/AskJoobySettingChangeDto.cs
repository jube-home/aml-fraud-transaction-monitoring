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

namespace Jube.Dto.Repository.AskJoobySetting
{
    [MessagePackObject]
    public class AskJoobySettingChangeDto
    {
        [Description("The new value as invariant culture text: a whole number, a decimal with a full stop, or True or False. Ignored for a reset.")]
        [Key(0)]
        public string? Value { get; set; }

        [Description("Why the change is being made, up to 500 characters. Optional.")]
        [Key(1)]
        public string? ChangeNote { get; set; }

        [Description("The latest version the editor saw. When another change has been made since, the save is refused so nothing is overwritten unseen. Optional.")]
        [Key(2)]
        public int? ExpectedVersion { get; set; }

        [Description("Numeric identifier of the tenant the change applies to; honoured for a landlord only, the caller's own tenant when omitted.")]
        [Key(3)]
        public int? TenantRegistryId { get; set; }
    }
}
