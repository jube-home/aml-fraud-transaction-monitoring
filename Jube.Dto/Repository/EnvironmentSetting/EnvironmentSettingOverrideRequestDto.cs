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
    [Description("A request to set, or clear, the override of one setting of one instance.")]
    [MessagePackObject]
    public class EnvironmentSettingOverrideRequestDto
    {
        [Description("The instance whose setting is changed: the host name of the node, as listed by the instances.")]
        [Key(0)]
        public string Instance { get; set; } = string.Empty;

        [Description(
            "The name of the setting, the same as its environment variable. It must be a setting the platform knows.")]
        [Key(1)]
        public string Key { get; set; } = string.Empty;

        [Description(
            "The value to run instead of the environment variable. Leave empty to clear the override. At most 4000 characters.")]
        [Key(2)]
        public string OverrideValue { get; set; } = string.Empty;

        [Description(
            "True to apply the change to every instance that reports the setting, not only the named instance.")]
        [Key(3)]
        public bool AllInstances { get; set; }

        [Description(
            "The version of the override as it was read, so that a change made by someone else in the meantime is refused. Leave empty to change without the check.")]
        [Key(4)]
        public int? Version { get; set; }
    }
}