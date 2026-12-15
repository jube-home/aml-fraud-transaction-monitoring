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

namespace Jube.Dto.ArchiverStagePerformanceCounter
{
    [GridEndpoint("ArchiverStagePerformanceCounter", Title = "Archiver stage performance", DefaultSort = "createdDate")]
    [GridRatio("averageMicroseconds", nameof(TotalMicroseconds), nameof(InvokeCount), Title = "Average", Unit = "µs",
        Order = 75, Format = GridFormat.Integer)]
    [MessagePackObject]
    public sealed record ArchiverStagePerformanceCounterDto(
        [property: Key(0)]
        [property: Description("Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property: Description("GUID of the Model this per-minute rollup belongs to.")]
        [property: ListColumn(Hidden = true)]
        Guid EntityAnalysisModelGuid,
        [property: Key(2)]
        [property: Description("Name of the Model this per-minute rollup belongs to.")]
        [property: ListColumn(Order = 10, Title = "Model")]
        string EntityAnalysisModelName,
        [property: Key(3)]
        [property:
            Description(
                "Which background archiver stage this row aggregates -- see StageName for the human-readable form.")]
        [property: ListColumn(Hidden = true)]
        [property: GridFilter(Param = "stageId", Label = "Stage")]
        [property: Options(typeof(ArchiverStage))]
        int StageId,
        [property: Key(4)]
        [property:
            Description(
                "Name of the background archiver stage this row aggregates -- BuildArchiveJson (serialising the invocation payload), CaseCreationDispatch (handing off to case creation), RdbmsArchiveWrite (the per-item RDBMS archive write or buffer insert), or BulkCopyArchiveBuffer (the periodic buffered bulk copy).")]
        [property: ListColumn(Order = 20, Title = "Stage")]
        string StageName,
        [property: Key(5)]
        [property:
            Description("Total microseconds spent in this stage across every item counted in this interval.")]
        [property: ListColumn(Order = 40, Title = "Total", Unit = "µs", Format = GridFormat.Integer)]
        long TotalMicroseconds,
        [property: Key(6)]
        [property: Description("The fastest single item of this stage in this interval, in microseconds.")]
        [property: ListColumn(Order = 50, Title = "Fastest", Unit = "µs", Format = GridFormat.Integer)]
        long MinMicroseconds,
        [property: Key(7)]
        [property: Description("The slowest single item of this stage in this interval, in microseconds.")]
        [property: ListColumn(Order = 60, Title = "Slowest", Unit = "µs", Format = GridFormat.Integer)]
        long MaxMicroseconds,
        [property: Key(8)]
        [property:
            Description(
                "Number of items counted in this interval; divide TotalMicroseconds by this for the average cost.")]
        [property: ListColumn(Order = 70, Title = "Count", Format = GridFormat.Integer)]
        int InvokeCount,
        [property: Key(9)]
        [property: Description("UTC timestamp this row's flush interval was written.")]
        [property: ListColumn(Order = 30, Title = "Written")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(10)]
        [property: Description("Hostname of the node that wrote this row.")]
        [property: ListColumn(Order = 90)]
        string Instance);
}