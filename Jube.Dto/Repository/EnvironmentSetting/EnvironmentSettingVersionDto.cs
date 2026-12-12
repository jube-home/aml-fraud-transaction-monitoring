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

namespace Jube.Dto.Repository.EnvironmentSetting
{
    [Description("One change made to the override of a setting.")]
    [MessagePackObject]
    public class EnvironmentSettingVersionDto
    {
        [Description("The instance the change applied to.")]
        [Key(0)]
        public string Instance { get; set; } = string.Empty;

        [Description("The name of the setting the change applied to.")]
        [Key(1)]
        public string Key { get; set; } = string.Empty;

        [Description("The override the setting took with this change. Empty when the change cleared the override.")]
        [Key(2)]
        public string OverrideValue { get; set; } = string.Empty;

        [Description("The number of the change for this instance and setting.")]
        [Key(3)]
        public int Version { get; set; }

        [Description("What the change did: 1 Set, 2 Clear.")]
        [Key(4)]
        public int ActionId { get; set; }

        [Description("True when the change was applied to every instance that reports the setting in one action.")]
        [Key(5)]
        public bool AllInstances { get; set; }

        [Description("When the change was made, in UTC.")]
        [Key(6)]
        public DateTime CreatedDate { get; set; }

        [Description("The user who made the change.")]
        [Key(7)]
        public string CreatedUser { get; set; } = string.Empty;
    }
}