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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum ExtractionSourceMember
    {
        [Description("Value")] Value = 0,
        [Description("Visible")] Visible = 1,
        [Description("Forced")] Forced = 2,
        [Description("Shadow")] Shadow = 3,
        [Description("Error")] Error = 4,
        [Description("Label")] HumanLabel = 5,
        [Description("Model name")] ModelName = 10,
        [Description("Response elevation")] ResponseElevationValue = 11,

        [Description("Response elevation name")]
        ResponseElevationName = 12,

        [Description("Response elevation outcome")]
        ResponseElevationOutcome = 13,

        [Description("Prevailing activation rule")]
        PrevailingActivationRuleName = 14,
        [Description("Activation rule count")] ActivationRuleCount = 15,
        [Description("Reference date")] ReferenceDate = 18,
        [Description("Created date")] CreatedDate = 19
    }
}