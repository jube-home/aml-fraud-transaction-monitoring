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
    public class AskJoobySettingListDto
    {
        [Description("The tenant the view is of: the one the caller is switched into.")]
        [Key(0)]
        public int TenantRegistryId { get; set; }

        [Description("True when the caller holds the permission to change settings.")]
        [Key(1)]
        public bool CanWrite { get; set; }

        [Description(
            "True when the caller is a landlord, who may change every editable setting of the tenant switched into.")]
        [Key(2)]
        public bool Landlord { get; set; }

        [Description("How many seconds a saved change can take to reach every node.")]
        [Key(3)]
        public int CacheSeconds { get; set; }

        [Description("Every setting, in catalogue order.")]
        [Key(4)]
        public List<AskJoobySettingViewDto> Settings { get; set; } = [];
    }
}