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

namespace Jube.Dto.BackgroundJobPerformanceCounter
{
    [GridEndpoint("BackgroundJobPerformanceCounter", Title = "Background job performance counter",
        DefaultSort = "createdDate")]
    [GridSearch(Label = "Job or instance contains")]
    [GridRatio("averageMilliseconds", nameof(TotalMilliseconds), nameof(Runs), Title = "Average", Order = 115,
        Unit = "ms", Format = GridFormat.Integer)]
    [MessagePackObject]
    public sealed record BackgroundJobPerformanceCounterDto(
        [property: Key(0)]
        [property: Description("Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property: Description("UTC timestamp this row's one minute sample was written.")]
        [property: ListColumn(Order = 10)]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Stable name of the background job, for example CachePruneTask, GraphJobs:Build or Purge:OpenTelemetryMetric. A row is written every minute even when the job did nothing.")]
        [property: ListColumn(Order = 20, Title = "Job")]
        string Job,
        [property: Key(3)]
        [property: Description("Hostname of the node that wrote this row.")]
        [property: ListColumn(Order = 30)]
        string Instance,
        [property: Key(4)]
        [property:
            Description(
                "1 while the job's loop or service is running, 0 once it has ended or faulted. A 0 on a job that should run forever is a dead job: see LastError and LastFailedDate for why.")]
        [property: ListColumn(Order = 40, Title = "Alive", Format = GridFormat.Integer)]
        int Alive,
        [property: Key(5)]
        [property:
            Description("How many loops or tasks sharing this job name are still running at sample time.")]
        [property: ListColumn(Order = 50, Title = "Workers", Format = GridFormat.Integer)]
        int Workers,
        [property: Key(6)]
        [property: Description("Cycles or items completed in this minute, successful or not.")]
        [property: ListColumn(Order = 60, Title = "Runs", Format = GridFormat.Integer)]
        long Runs,
        [property: Key(7)]
        [property: Description("Runs in this minute that failed.")]
        [property: ListColumn(Order = 70, Title = "Failures", Format = GridFormat.Integer)]
        long Failures,
        [property: Key(8)]
        [property: Description("Runs in this minute that had nothing to do or deferred their work.")]
        [property: ListColumn(Order = 80, Title = "Skipped", Format = GridFormat.Integer)]
        long Skipped,
        [property: Key(9)]
        [property:
            Description(
                "Things processed in this minute, for example rows purged, events drained or messages relayed.")]
        [property: ListColumn(Order = 90, Title = "Items", Format = GridFormat.Integer)]
        long Items,
        [property: Key(10)]
        [property:
            Description(
                "Total milliseconds spent in runs that completed in this minute; divide by Runs for the average.")]
        [property: ListColumn(Order = 100, Title = "Total", Unit = "ms", Format = GridFormat.Integer)]
        long TotalMilliseconds,
        [property: Key(11)]
        [property: Description("The slowest single run that completed in this minute, in milliseconds.")]
        [property: ListColumn(Order = 110, Title = "Max", Unit = "ms", Format = GridFormat.Integer)]
        long MaximumMilliseconds,
        [property: Key(12)]
        [property:
            Description(
                "How long the oldest run still in flight had been running at sample time, in milliseconds; 0 when none is in flight. A value far above the job's normal maximum means the job is stuck.")]
        [property: ListColumn(Order = 120, Title = "Running now", Unit = "ms", Format = GridFormat.Integer)]
        long RunningMilliseconds,
        [property: Key(13)]
        [property:
            Description(
                "How many runs in a row had failed up to sample time; resets on the next success. A job at 3 or more is being warned about in the log.")]
        [property: ListColumn(Order = 130, Title = "Consecutive failures", Format = GridFormat.Integer)]
        int ConsecutiveFailures,
        [property: Key(14)]
        [property: Description("UTC time the most recent run started, if any since the node started.")]
        [property: ListColumn(Order = 140, Title = "Last started", Format = GridFormat.DateTime)]
        DateTime? LastStartedDate,
        [property: Key(15)]
        [property: Description("UTC time the most recent run finished, if any since the node started.")]
        [property: ListColumn(Order = 150, Title = "Last completed", Format = GridFormat.DateTime)]
        DateTime? LastCompletedDate,
        [property: Key(16)]
        [property:
            Description("UTC time of the most recent failure or unexpected end, if any since the node started.")]
        [property: ListColumn(Order = 160, Title = "Last failed", Format = GridFormat.DateTime)]
        DateTime? LastFailedDate,
        [property: Key(17)]
        [property:
            Description(
                "Category of the most recent failure followed by a reference, for example DatabaseTimeout (ref 1a2b3c4d); never the exception text. Search the application log for the reference to find the full error.")]
        [property: ListColumn(Order = 170, Title = "Last error")]
        string? LastError);
}