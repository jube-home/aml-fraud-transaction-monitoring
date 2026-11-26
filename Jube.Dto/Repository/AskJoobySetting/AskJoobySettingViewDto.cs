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
    public class AskJoobySettingViewDto
    {
        [Description("The name of the setting, the same as its environment variable.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("The group the setting belongs to as an integer: 1 TurnLimits, 2 Retrieval, 3 Validation, 4 ModelBehaviour, 5 RateLimits, 6 Tools, 7 ChatAudit, 8 Infrastructure, 9 RoutingAndContext, 10 StayingOnTrail.")]
        [Key(1)]
        public int CategoryId { get; set; }

        [Description("A short name for the setting, in English.")]
        [Key(2)]
        public string Label { get; set; } = string.Empty;

        [Description("What the setting does, why it exists and how to tune it, in English.")]
        [Key(3)]
        public string Description { get; set; } = string.Empty;

        [Description("The kind of value as an integer: 1 Int, 2 Decimal, 3 Bool, 4 String.")]
        [Key(4)]
        public int TypeId { get; set; }

        [Description("The unit the value is counted in, such as seconds. Empty when it has none.")]
        [Key(5)]
        public string Unit { get; set; } = string.Empty;

        [Description("The smallest value allowed, or null when the setting has no numeric range.")]
        [Key(6)]
        public string? Min { get; set; }

        [Description("The largest value allowed, which nobody can pass, or null when the setting has no numeric range.")]
        [Key(7)]
        public string? Max { get; set; }

        [Description("The built in default, or null when there is none.")]
        [Key(8)]
        public string? Default { get; set; }

        [Description("The value in force at the scope being viewed. Always null for a secret.")]
        [Key(9)]
        public string? EffectiveValue { get; set; }

        [Description("Where the effective value comes from: Default, Environment, Global or Tenant.")]
        [Key(10)]
        public string Source { get; set; } = string.Empty;

        [Description("The tenant override, where one is stored, even when it is ignored.")]
        [Key(11)]
        public string? TenantValue { get; set; }

        [Description("The override that applies to every tenant, where one is stored.")]
        [Key(12)]
        public string? GlobalValue { get; set; }

        [Description("The value set in the environment, where one was explicitly set. Null for a secret.")]
        [Key(13)]
        public string? EnvironmentValue { get; set; }

        [Description("Who may override it as an integer: 1 LandlordOnly, 2 TenantTighten, 3 TenantFree, 4 EnvironmentOnly.")]
        [Key(14)]
        public int OverrideModeId { get; set; }

        [Description("True when a change only takes effect after the service restarts.")]
        [Key(15)]
        public bool RestartRequired { get; set; }

        [Description("True for a key or password, whose value is never returned.")]
        [Key(16)]
        public bool Secret { get; set; }

        [Description("For a secret, true when a value has been set in the environment.")]
        [Key(17)]
        public bool IsSet { get; set; }

        [Description("The version of the override in force, or 0 when none is.")]
        [Key(18)]
        public int Version { get; set; }

        [Description("The latest version number ever written for this key at this scope, which a change must quote so two edits cannot overwrite each other.")]
        [Key(19)]
        public int LatestVersion { get; set; }

        [Description("None, InvalidIgnored when a stored value is outside its range and is ignored, or AboveCeilingIgnored when a tenant value exceeds the global one and is ignored.")]
        [Key(20)]
        public string Note { get; set; } = string.Empty;

        [Description("True when the caller may change this setting at the scope being viewed.")]
        [Key(21)]
        public bool Editable { get; set; }

        [Description("For a tenant scope, the value a limit may not exceed, taken from the global override, the environment or the default.")]
        [Key(22)]
        public string? Ceiling { get; set; }
    }
}
