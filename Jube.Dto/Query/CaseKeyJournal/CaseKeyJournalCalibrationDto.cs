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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [MessagePackObject]
    public class CaseKeyJournalCalibrationDto
    {
        [Description("The scale the score is on, as the engine recorded it.")]
        [Key(0)]
        public string? Space { get; set; }

        [Description("True when the score is a calibrated probability.")]
        [Key(1)]
        public bool? Calibrated { get; set; }

        [Description("The calibration method, as the engine recorded it.")]
        [Key(2)]
        public string? Method { get; set; }

        [Description("When the calibration was validated (UTC).")]
        [Key(3)]
        public DateTimeOffset? ValidatedDate { get; set; }

        [Description("How many cases the validation rests on.")]
        [Key(4)]
        public int? Sample { get; set; }

        [Description("The Brier score at validation; lower is better.")]
        [Key(5)]
        public double? Brier { get; set; }

        [Description("Calibration intercept at validation; 0 is ideal.")]
        [Key(6)]
        public double? Intercept { get; set; }

        [Description("Calibration slope at validation; 1 is ideal.")]
        [Key(7)]
        public double? Slope { get; set; }

        [Description("The reliability bands: for each range of scores, the rate predicted and the rate observed.")]
        [Key(8)]
        public List<CaseKeyJournalCalibrationBandDto> Bands { get; set; } = [];
    }
}