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
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.DynamicSqlPerformanceCounter
{
    [GridEndpoint("DynamicSqlPerformanceCounter", Title = "Dynamic SQL performance counter",
        DefaultSort = "createdDate")]
    [GridSearch(Label = "Consumer or instance contains")]
    [GridRatio("averageMilliseconds", nameof(TotalMilliseconds), nameof(Executions), Title = "Average", Order = 95,
        Unit = "ms", Format = GridFormat.Integer)]
    [MessagePackObject]
    public sealed record DynamicSqlPerformanceCounterDto(
        [property: Key(0)]
        [property: Description("Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property: Description("UTC timestamp this row's one minute interval was written.")]
        [property: ListColumn(Order = 10)]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Stable name of the caller that ran the statements, for example AskJooby, DashboardCard, CaseForm or Other. Rows exist only for intervals in which the consumer ran something.")]
        [property: ListColumn(Order = 20, Title = "Consumer")]
        string Consumer,
        [property: Key(3)]
        [property: Description("Hostname of the node that wrote this row.")]
        [property: ListColumn(Order = 30)]
        string Instance,
        [property: Key(4)]
        [property: Description("Statements executed in this interval, whatever the outcome.")]
        [property: ListColumn(Order = 40, Title = "Executions", Format = GridFormat.Integer)]
        long Executions,
        [property: Key(5)]
        [property:
            Description("Statements that failed for any reason other than a timeout or a cancellation.")]
        [property: ListColumn(Order = 50, Title = "Failures", Format = GridFormat.Integer)]
        long Failures,
        [property: Key(6)]
        [property:
            Description(
                "Statements stopped by the statement timeout (SQLSTATE 57014) or by the client command timeout.")]
        [property: ListColumn(Order = 60, Title = "Timeouts", Format = GridFormat.Integer)]
        long Timeouts,
        [property: Key(7)]
        [property:
            Description("Statements cancelled by the caller, for example a closed browser tab or a shutdown.")]
        [property: ListColumn(Order = 70, Title = "Cancellations", Format = GridFormat.Integer)]
        long Cancellations,
        [property: Key(8)]
        [property: Description("Statements whose result was truncated or rejected by a row cap.")]
        [property: ListColumn(Order = 80, Title = "Row limit hits", Format = GridFormat.Integer)]
        long RowLimitHits,
        [property: Key(9)]
        [property: Description("Rows returned across the statements in this interval.")]
        [property: ListColumn(Order = 90, Title = "Rows", Format = GridFormat.Integer)]
        long Rows,
        [property: Key(10)]
        [property:
            Description("Total milliseconds spent executing the statements; divide by Executions for the average.")]
        [property: ListColumn(Order = 100, Title = "Total", Unit = "ms", Format = GridFormat.Integer)]
        long TotalMilliseconds,
        [property: Key(11)]
        [property: Description("The slowest single statement in this interval, in milliseconds.")]
        [property: ListColumn(Order = 110, Title = "Max", Unit = "ms", Format = GridFormat.Integer)]
        long MaximumMilliseconds);
}