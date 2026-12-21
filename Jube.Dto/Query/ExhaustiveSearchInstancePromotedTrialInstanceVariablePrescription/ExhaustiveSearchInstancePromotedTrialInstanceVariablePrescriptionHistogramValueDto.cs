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

namespace Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription
{
    [Description("One histogram bin of a promoted trial instance variable's prescription.")]
    [MessagePackObject]
    public class ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionHistogramValueDto
    {
        [Description("Frequency of values in the bin.")]
        [Key(0)]
        public int Frequency { get; set; }

        [Description("Start of the bin range.")]
        [Key(1)]
        public double Bin { get; set; }

        [Description("End of the bin range.")]
        [Key(2)]
        public double BinEnd { get; set; }
    }
}