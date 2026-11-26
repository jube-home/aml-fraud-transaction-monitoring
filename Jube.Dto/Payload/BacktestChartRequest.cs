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

namespace Jube.Dto.Payload
{
    [MessagePackObject]
    public sealed record BacktestChartTag(
        [property: Key(0)] [property: Description("The tag name.")]
        string Name,
        [property: Key(1)] [property: Description("How many transactions carry the tag.")]
        long Count);

    [MessagePackObject]
    public sealed record BacktestChartRequest(
        [property: Key(0)] [property: Description("True to draw for a dark theme.")]
        bool Dark,
        [property: Key(1)] [property: Description("How many transactions the backtest read.")]
        long Scanned,
        [property: Key(2)] [property: Description("How many of them the filter kept and the rule was tried on.")]
        long Evaluated,
        [property: Key(3)] [property: Description("How many of the evaluated transactions the rule matched.")]
        long Fired,
        [property: Key(4)] [property: Description("How many of the evaluated transactions are in the positive class.")]
        long Positives,
        [property: Key(5)] [property: Description("Matched and in the positive class.")]
        long TruePositives,
        [property: Key(6)] [property: Description("Matched and not in the positive class.")]
        long FalsePositives,
        [property: Key(7)] [property: Description("Not matched and in the positive class.")]
        long FalseNegatives,
        [property: Key(8)] [property: Description("Not matched and not in the positive class.")]
        long TrueNegatives,
        [property: Key(9)] [property: Description("True when a positive class was defined, so the four outcome counts mean something.")]
        bool ClassDefined,
        [property: Key(10)] [property: Description("Tag names with their counts; the 30 most frequent are drawn.")]
        IReadOnlyList<BacktestChartTag> Tags);
}
