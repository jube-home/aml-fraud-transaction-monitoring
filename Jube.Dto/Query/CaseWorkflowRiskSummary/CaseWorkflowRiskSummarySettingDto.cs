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

namespace Jube.Dto.Query.CaseWorkflowRiskSummary
{
    [Description("One ranking setting with the value in force.")]
    [MessagePackObject]
    public class CaseWorkflowRiskSummarySettingDto
    {
        [Description(
            "1 evidence trust, 2 overlap discount, 3 prior cases, 4 prior confirmed rate, 5 deadline near days, 6 key history half life days, 7 impact weights, 8 money bands, 9 quality review sample rate.")]
        [Key(0)]
        public int SettingId { get; set; }

        [Description("The value in force.")]
        [Key(1)]
        public string Value { get; set; } = string.Empty;

        [Description("True when the workflow leaves the setting empty and the environment default applies.")]
        [Key(2)]
        public bool EnvironmentDefault { get; set; }
    }
}