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
    [Description("How well the score was calibrated, with its reliability bands.")]
    [MessagePackObject]
    public class CaseKeyJournalCalibrationBandDto
    {
        [Description("Lower bound of the band of scores.")]
        [Key(0)]
        public double? Lower { get; set; }

        [Description("Upper bound of the band of scores.")]
        [Key(1)]
        public double? Upper { get; set; }

        [Description("The rate the model predicts for scores in the band.")]
        [Key(2)]
        public double? Expected { get; set; }

        [Description("The rate observed for scores in the band at validation.")]
        [Key(3)]
        public double? Observed { get; set; }

        [Description("How many validation cases fell in the band.")]
        [Key(4)]
        public int? Count { get; set; }
    }
}