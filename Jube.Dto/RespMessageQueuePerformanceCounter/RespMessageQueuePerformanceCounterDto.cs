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

namespace Jube.Dto.RespMessageQueuePerformanceCounter
{
    [GridEndpoint("RespMessageQueuePerformanceCounter", Title = "Message queue performance counter",
        DefaultSort = "createdDate")]
    [MessagePackObject]
    public sealed record RespMessageQueuePerformanceCounterDto(
        [property: Key(0)]
        [property: Description("Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        int Id,
        [property: Key(1)]
        [property: Description("UTC timestamp this row's sample was written.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property: Description("Tenant that owns the queue.")]
        [property: ListColumn(Order = 20, Title = "Tenant", Format = GridFormat.Integer)]
        int TenantRegistryId,
        [property: Key(3)]
        [property: Description("Name of the model of the queue; empty for the tag queue, which is one per tenant.")]
        [property: ListColumn(Order = 30, Title = "Model")]
        string? EntityAnalysisModelName,
        [property: Key(4)]
        [property: Description("Which message queue the row is about -- see QueueName for the human-readable form.")]
        [property: ListColumn(Hidden = true)]
        [property: GridFilter(Param = "queueId", Label = "Queue")]
        [property: Options(typeof(RespMessageQueueKind))]
        int QueueId,
        [property: Key(5)]
        [property:
            Description(
                "Name of the message queue: Archive, Case, Activation watcher, Notification, Webhook, Process, Tag, Asynchronous invocation or Graph.")]
        [property: ListColumn(Order = 40, Title = "Queue")]
        string QueueName,
        [property: Key(6)]
        [property:
            Description("Messages waiting in the whole queue at sample time, not counting those a node holds in hand.")]
        [property: ListColumn(Order = 50, Title = "Depth", Format = GridFormat.Integer)]
        long Depth,
        [property: Key(7)]
        [property: Description("Messages this node put into the queue since its last sample.")]
        [property: ListColumn(Order = 60, Title = "Enqueued", Format = GridFormat.Integer)]
        long Enqueued,
        [property: Key(8)]
        [property:
            Description(
                "Messages this node took off the queue since its last sample, those it dead lettered included.")]
        [property: ListColumn(Order = 70, Title = "Processed", Format = GridFormat.Integer)]
        long Processed,
        [property: Key(9)]
        [property:
            Description("Messages this node returned to the head of the queue after a failure since its last sample.")]
        [property: ListColumn(Order = 80, Title = "Requeued", Format = GridFormat.Integer)]
        long Requeued,
        [property: Key(10)]
        [property: Description("Messages this node wrote to the dead letter table since its last sample.")]
        [property: ListColumn(Order = 90, Title = "Dead lettered", Format = GridFormat.Integer)]
        long DeadLettered,
        [property: Key(11)]
        [property: Description("Hostname of the node that wrote the row.")]
        [property: ListColumn(Order = 100, Title = "Instance")]
        string Instance);
}