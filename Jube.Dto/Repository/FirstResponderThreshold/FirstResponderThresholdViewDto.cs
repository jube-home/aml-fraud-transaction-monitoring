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

namespace Jube.Dto.Repository.FirstResponderThreshold
{
    [MessagePackObject]
    public class FirstResponderThresholdViewDto
    {
        [Description("The stable key of the check, such as Runtime.CpuShare, matching the check key of a result.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("The family of the check as an integer, as on a result.")]
        [Key(1)]
        public int FamilyId { get; set; }

        [Description("The severity a match is reported with as an integer: 1 Alert, 2 Note.")]
        [Key(2)]
        public int SeverityId { get; set; }

        [Description("A short name for the check, in the language of the caller.")]
        [Key(3)]
        public string Title { get; set; } = string.Empty;

        [Description("What the check measures and what a match means, in the language of the caller.")]
        [Key(4)]
        public string Meaning { get; set; } = string.Empty;

        [Description("The unit the threshold is counted in, such as seconds or percent.")]
        [Key(5)]
        public string Unit { get; set; } = string.Empty;

        [Description(
            "How the observed value is compared with the threshold as an integer: 1 Above, 2 Below, 3 AtOrAbove, 4 AtOrBelow.")]
        [Key(6)]
        public int ComparisonId { get; set; }

        [Description("The threshold in the code catalogue. Null for a key the catalogue no longer knows.")]
        [Key(7)]
        public double? Default { get; set; }

        [Description(
            "The threshold a landlord has set in place of the default. Null when there is no override or it only switches the check off.")]
        [Key(8)]
        public double? OverrideValue { get; set; }

        [Description(
            "The threshold every run and health evaluation uses now. Null for a key the catalogue no longer knows.")]
        [Key(9)]
        public double? EffectiveValue { get; set; }

        [Description("Where the effective threshold comes from as an integer: 1 Default, 2 Override.")]
        [Key(10)]
        public int SourceId { get; set; }

        [Description(
            "True when the check is evaluated; false when a landlord has switched it off, so it never matches.")]
        [Key(11)]
        public bool Active { get; set; }

        [Description("True when a live override is stored for the check.")]
        [Key(12)]
        public bool IsSet { get; set; }

        [Description(
            "False for the check that reports a source could not be read, whose threshold is fixed and which can only be switched off.")]
        [Key(13)]
        public bool ValueEditable { get; set; }

        [Description(
            "True when an override is stored for a key the catalogue no longer knows. It is ignored and can only be reset.")]
        [Key(14)]
        public bool Orphaned { get; set; }

        [Description("The smallest threshold allowed.")]
        [Key(15)]
        public double Min { get; set; }

        [Description(
            "The largest threshold allowed: 100 for a percent, otherwise a ceiling no real threshold reaches.")]
        [Key(16)]
        public double Max { get; set; }

        [Description(
            "The latest version of the check, to send back as the expected version with a change. 0 when it has never been changed.")]
        [Key(17)]
        public int Version { get; set; }

        [Description("Who last changed the override.")]
        [Key(18)]
        public string? UpdatedUser { get; set; }

        [Description("When the override was last changed, in UTC.")]
        [Key(19)]
        public DateTime? UpdatedDate { get; set; }
    }
}