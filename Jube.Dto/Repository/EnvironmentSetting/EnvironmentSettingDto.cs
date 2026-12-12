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
    [Description(
        "One setting of the platform as one running instance reports it, with the override a landlord has set for it.")]
    [MessagePackObject]
    public class EnvironmentSettingDto
    {
        [Description("The identity of the row.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The instance that reports the setting: the host name of the node.")]
        [Key(1)]
        public string Instance { get; set; } = string.Empty;

        [Description("The name of the setting, the same as its environment variable.")]
        [Key(2)]
        public string Key { get; set; } = string.Empty;

        [Description(
            "What the instance is running, with any [@Token@] placeholder unresolved. Empty when the setting has no value.")]
        [Key(3)]
        public string Value { get; set; } = string.Empty;

        [Description("Where the running value came from: 1 Default, 2 Environment variable, 3 Override.")]
        [Key(4)]
        public int SourceId { get; set; }

        [Description("The value a landlord has asked the instance to run. Empty when there is no override.")]
        [Key(5)]
        public string OverrideValue { get; set; } = string.Empty;

        [Description("When the instance last reported this setting, in UTC.")]
        [Key(6)]
        public DateTime ReportedDate { get; set; }

        [Description(
            "The number of the latest change made to the override. Send it back when changing the override so that two landlords cannot save over each other.")]
        [Key(7)]
        public int Version { get; set; }

        [Description("When the override was last changed, in UTC.")]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Description("The user who last changed the override.")]
        [Key(9)]
        public string UpdatedUser { get; set; } = string.Empty;
    }
}