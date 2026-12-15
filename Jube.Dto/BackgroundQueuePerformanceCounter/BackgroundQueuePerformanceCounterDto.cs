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

namespace Jube.Dto.BackgroundQueuePerformanceCounter
{
    [GridEndpoint("BackgroundQueuePerformanceCounter", Title = "Background queue performance counter",
        DefaultSort = "createdDate")]
    [GridSearch(Label = "Queue or instance contains")]
    [MessagePackObject]
    public sealed record BackgroundQueuePerformanceCounterDto(
        [property: Key(0)]
        [property:
            Description(
                "Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property:
            Description(
                "UTC timestamp this row's one minute sample was written.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Stable name of the queue, buffer, backlog or gauge, for example CaseNarrativeRefreshQueue, "
                + "WafAttackCapture, ApplicationLogCapture, ProcessOutbox:Dead, AMQP:jubeProcesses or "
                + "ConnectionPool:Busy. A row is written every minute even when the queue is empty.")]
        [property: ListColumn(Order = 20, Title = "Queue")]
        string Queue,
        [property: Key(3)]
        [property:
            Description(
                "Hostname of the node that wrote the row.")]
        [property: ListColumn(Order = 30, Title = "Instance")]
        string Instance,
        [property: Key(4)]
        [property:
            Description(
                "Items waiting at sample time: rows for the ProcessOutbox queues, messages for the AMQP queues. For "
                + "the AMQP :Consumers and ConnectionPool gauges it is the gauge value itself.")]
        [property: ListColumn(Order = 40, Title = "Depth", Format = GridFormat.Integer)]
        long Depth,
        [property: Key(5)]
        [property:
            Description(
                "The highest depth seen in the minute where the queue tracks it cheaply; otherwise equal to Depth.")]
        [property: ListColumn(Order = 50, Title = "Max depth", Format = GridFormat.Integer)]
        long MaximumDepth,
        [property: Key(6)]
        [property:
            Description(
                "Items added in the minute, where the queue already counts them; otherwise 0.")]
        [property: ListColumn(Order = 60, Title = "Enqueued", Format = GridFormat.Integer)]
        long Enqueued,
        [property: Key(7)]
        [property:
            Description(
                "Items taken out in the minute, where the queue already counts them; otherwise 0.")]
        [property: ListColumn(Order = 70, Title = "Dequeued", Format = GridFormat.Integer)]
        long Dequeued,
        [property: Key(8)]
        [property:
            Description(
                "Items refused or discarded in the minute because the queue was full, where the queue already counts "
                + "them; otherwise 0. Any value above 0 means work was lost.")]
        [property: ListColumn(Order = 80, Title = "Dropped", Format = GridFormat.Integer)]
        long Dropped,
        [property: Key(9)]
        [property:
            Description(
                "Age of the oldest waiting item at sample time in milliseconds, where known; empty where the queue "
                + "cannot say.")]
        [property: ListColumn(Order = 90, Title = "Oldest waiting", Unit = "ms", Format = GridFormat.Integer)]
        long? OldestMilliseconds);
}