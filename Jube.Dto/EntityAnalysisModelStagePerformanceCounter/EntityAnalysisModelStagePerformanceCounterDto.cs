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

namespace Jube.Dto.EntityAnalysisModelStagePerformanceCounter
{
    [GridEndpoint("EntityAnalysisModelStagePerformanceCounter", Title = "Model stage performance counter",
        DefaultSort = "createdDate")]
    [GridFilter(Param = "stageId", Label = "Stage",
        Choices =
        [
            "1=Parse", "2=CheckIntegrityAndUpsert", "3=InlineFunctions", "4=InlineScripts", "5=Gateway",
            "6=CacheDbStorage", "7=Sanctions", "8=TtlCounters", "9=AbstractionRulesWithSearchKeys", "10=JoinReadTasks",
            "11=AbstractionRulesWithoutSearchKeys", "12=AbstractionCalculations", "13=ExhaustiveAdaptation",
            "14=HttpAdaptation", "15=Activation", "16=JoinWriteTasks", "17=WriteResponse", "18=BuildArchivePayload",
            "19=AdvancedAnalyticsAdaptation", "20=Graph", "21=Svirfd", "22=Idempotency"
        ])]
    [GridRatio("averageMicroseconds", nameof(TotalMicroseconds), nameof(InvokeCount), Title = "Average", Order = 70,
        Unit = "µs", Format = GridFormat.Integer)]
    [MessagePackObject]
    public sealed record EntityAnalysisModelStagePerformanceCounterDto(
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
        [property: ListColumn(Order = 10, Title = "Entity Analysis Model")]
        string EntityAnalysisModelName,
        [property: Key(3)]
        [property:
            Description(
                "Which invocation pipeline stage this row aggregates -- see StageName for the human-readable form.")]
        [property: ListColumn(Hidden = true)]
        int StageId,
        [property: Key(4)]
        [property:
            Description("Name of the invocation pipeline stage this row aggregates (e.g. Parse, Gateway, Activation).")]
        [property: ListColumn(Order = 20, Title = "Stage")]
        string StageName,
        [property: Key(5)]
        [property:
            Description("Total microseconds spent in this stage across every invocation counted in this interval.")]
        [property: ListColumn(Order = 40, Title = "Total", Unit = "µs", Format = GridFormat.Integer)]
        long TotalMicroseconds,
        [property: Key(6)]
        [property: Description("The fastest single invocation of this stage in this interval, in microseconds.")]
        [property: ListColumn(Order = 50, Title = "Min", Unit = "µs", Format = GridFormat.Integer)]
        long MinMicroseconds,
        [property: Key(7)]
        [property: Description("The slowest single invocation of this stage in this interval, in microseconds.")]
        [property: ListColumn(Order = 60, Title = "Max", Unit = "µs", Format = GridFormat.Integer)]
        long MaxMicroseconds,
        [property: Key(8)]
        [property:
            Description(
                "Number of invocations counted in this interval; divide TotalMicroseconds by this for the average cost.")]
        [property: ListColumn(Hidden = true)]
        int InvokeCount,
        [property: Key(9)]
        [property: Description("UTC timestamp this row's flush interval was written.")]
        [property: ListColumn(Order = 30)]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(10)]
        [property: Description("Hostname of the node that wrote this row.")]
        [property: ListColumn(Order = 80)]
        string Instance);
}