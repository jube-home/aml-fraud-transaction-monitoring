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

// ReSharper disable NotAccessedPositionalProperty.Global

using System.ComponentModel;
using MessagePack;

namespace Jube.Dto.Payload
{
    [MessagePackObject]
    public sealed record ColumnStatistics(
        [property: Key(0)]
        [property: Description("Smallest value of the column.")]
        double Min,
        [property: Key(1)]
        [property: Description("Largest value of the column.")]
        double Max,
        [property: Key(2)]
        [property: Description("Arithmetic mean of the column.")]
        double Mean,
        [property: Key(3)]
        [property: Description("Median of the column.")]
        double Median,
        [property: Key(4)]
        [property: Description("Standard deviation of the column.")]
        double StandardDeviation,
        [property: Key(5)]
        [property: Description("Histogram of the column, one bucket per bin; empty when the column has no values.")]
        IReadOnlyList<HistogramBucket?>? Histogram,
        [property: Key(6)]
        [property: Description("Number of values the statistics were computed over.")]
        int Count,
        [property: Key(7)]
        [property: Description("First quartile, the value a quarter of the values fall below.")]
        double FirstQuartile,
        [property: Key(8)]
        [property: Description("Third quartile, the value three quarters of the values fall below.")]
        double ThirdQuartile,
        [property: Key(9)]
        [property:
            Description(
                "Lower end of the box plot whisker: the smallest value not more than 1.5 times the interquartile range below the first quartile.")]
        double LowerWhisker,
        [property: Key(10)]
        [property:
            Description(
                "Upper end of the box plot whisker: the largest value not more than 1.5 times the interquartile range above the third quartile.")]
        double UpperWhisker,
        [property: Key(11)]
        [property: Description("Number of values beyond the whiskers.")]
        int OutlierCount,
        [property: Key(12)]
        [property:
            Description(
                "The values beyond the whiskers, thinned to at most 100 evenly spaced values when there are more.")]
        IReadOnlyList<double>? Outliers);
}