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
    public sealed record WatcherSummaryRule(
        [property: Key(0)]
        [property: Description("Name of the activation rule.")]
        string Name,
        [property: Key(1)]
        [property: Description("How many times the rule activated.")]
        int Frequency,
        [property: Key(2)]
        [property: Description("The aggregate response elevation of the rule's activations.")]
        double Aggregate);

    [MessagePackObject]
    public sealed record WatcherSummaryChartRequest(
        [property: Key(0)]
        [property: Description("True to draw for a dark theme.")]
        bool Dark,
        [property: Key(1)]
        [property: Description("Colour of the columns as a CSS colour. The default colour when omitted.")]
        string? ColumnColour,
        [property: Key(2)]
        [property: Description("Colour of the line as a CSS colour. The default colour when omitted.")]
        string? LineColour,
        [property: Key(3)]
        [property: Description("The rules to draw, in the order given.")]
        IReadOnlyList<WatcherSummaryRule?>? Rules);
}