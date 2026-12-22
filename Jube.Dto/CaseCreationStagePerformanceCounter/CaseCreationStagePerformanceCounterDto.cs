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

namespace Jube.Dto.CaseCreationStagePerformanceCounter
{
    [GridEndpoint("CaseCreationStagePerformanceCounter", Title = "Case creation stage performance counter",
        DefaultSort = "createdDate")]
    [GridFilter(Param = "stageId", Label = "Stage",
        Choices =
        [
            "1=ExistingCasePriorityLookup", "2=WorkflowStatusLookupAndPersist", "3=Notification", "4=HttpEndpoint"
        ])]
    [GridRatio("averageMicroseconds", nameof(TotalMicroseconds), nameof(InvokeCount), Title = "Average", Order = 60,
        Unit = "µs", Format = GridFormat.Integer)]
    [MessagePackObject]
    public sealed record CaseCreationStagePerformanceCounterDto(
        [property: Key(0)]
        [property: Description("Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property:
            Description(
                "Which background case creation stage this row aggregates -- see StageName for the human-readable form.")]
        [property: ListColumn(Hidden = true)]
        int StageId,
        [property: Key(2)]
        [property:
            Description(
                "Name of the background case creation stage this row aggregates -- ExistingCasePriorityLookup, WorkflowStatusLookupAndPersist, Notification (only when case notifications are enabled), or HttpEndpoint (only when a case HTTP callback is enabled). Not scoped to any Model -- case creation is a single global queue shared by every model.")]
        [property: ListColumn(Order = 10, Title = "Stage")]
        string StageName,
        [property: Key(3)]
        [property:
            Description("Total microseconds spent in this stage across every case counted in this interval.")]
        [property: ListColumn(Order = 30, Title = "Total", Unit = "µs", Format = GridFormat.Integer)]
        long TotalMicroseconds,
        [property: Key(4)]
        [property: Description("The fastest single case of this stage in this interval, in microseconds.")]
        [property: ListColumn(Order = 40, Title = "Min", Unit = "µs", Format = GridFormat.Integer)]
        long MinMicroseconds,
        [property: Key(5)]
        [property: Description("The slowest single case of this stage in this interval, in microseconds.")]
        [property: ListColumn(Order = 50, Title = "Max", Unit = "µs", Format = GridFormat.Integer)]
        long MaxMicroseconds,
        [property: Key(6)]
        [property:
            Description(
                "Number of cases counted in this interval; divide TotalMicroseconds by this for the average cost.")]
        [property: ListColumn(Hidden = true)]
        int InvokeCount,
        [property: Key(7)]
        [property: Description("UTC timestamp this row's flush interval was written.")]
        [property: ListColumn(Order = 20)]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(8)]
        [property: Description("Hostname of the node that wrote this row.")]
        [property: ListColumn(Order = 70)]
        string Instance);
}