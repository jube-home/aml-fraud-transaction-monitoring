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
        [Description("Global when the overrides shown apply to every tenant, Tenant when they apply to one.")]
        [Key(0)]
        public string Scope { get; set; } = string.Empty;

        [Description("The tenant the view is of, or null for the global scope.")]
        [Key(1)]
        public int? TenantRegistryId { get; set; }

        [Description("True when the caller holds the permission to change settings.")]
        [Key(2)]
        public bool CanWrite { get; set; }

        [Description("True when the caller is a landlord, who may view and edit the global scope and any tenant.")]
        [Key(3)]
        public bool Landlord { get; set; }

        [Description("How many seconds a saved change can take to reach every node.")]
        [Key(4)]
        public int CacheSeconds { get; set; }

        [Description("Every setting, in catalogue order.")]
        [Key(5)]
        public List<AskJoobySettingViewDto> Settings { get; set; } = [];
    }
}
