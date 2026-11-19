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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.AskJooby.Settings.Models
{
    public sealed record AskJoobySettingDefinition(
        string Key,
        AskJoobySettingCategory Category,
        AskJoobySettingType Type,
        string? Default,
        decimal? Min,
        decimal? Max,
        string Unit,
        AskJoobyOverrideMode Mode,
        bool RestartRequired,
        bool Secret,
        string Label,
        string Description,
        string Introduced)
    {
        public bool IsNumeric => Type is AskJoobySettingType.Int or AskJoobySettingType.Decimal;

        public bool IsLimit => Mode == AskJoobyOverrideMode.TenantTighten;

        public bool TenantMayOverride => Mode is AskJoobyOverrideMode.TenantTighten or AskJoobyOverrideMode.TenantFree;

        public bool Editable => Mode != AskJoobyOverrideMode.EnvironmentOnly && !Secret;
    }
}
