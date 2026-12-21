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

using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public static class RespMessageQueueChecks
    {
        public const string Source = "RespMessageQueues";
        public const string Depth = "RespMessageQueues.Depth";
        public const string Requeued = "RespMessageQueues.Requeued";
        public const string DeadLettered = "RespMessageQueues.DeadLettered";
        public const string Stalled = "RespMessageQueues.Stalled";

        private const string QueueName =
            "CASE \"QueueId\" WHEN 1 THEN 'Archive' WHEN 2 THEN 'Case' WHEN 3 THEN 'ActivationWatcher' " +
            "WHEN 4 THEN 'Notification' WHEN 5 THEN 'Webhook' WHEN 6 THEN 'Process' WHEN 7 THEN 'Tag' " +
            "WHEN 8 THEN 'AsyncInvoke' WHEN 9 THEN 'Graph' " +
            "WHEN 10 THEN 'HoldLeg' END";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Queues, "message queue counters", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespMessageQueuePerformanceCounter", "CreatedDate",
                        [
                            "'tenant ' || \"TenantRegistryId\"::text",
                            "'model ' || \"EntityAnalysisModelId\"::text",
                            QueueName
                        ],
                        [
                            new FirstResponderMeasure("depth", FirstResponderMeasureKind.Latest, "\"Depth\""),
                            new FirstResponderMeasure("processed", FirstResponderMeasureKind.Sum, "\"Processed\""),
                            new FirstResponderMeasure("requeued", FirstResponderMeasureKind.Sum, "\"Requeued\""),
                            new FirstResponderMeasure("deadLettered", FirstResponderMeasureKind.Sum,
                                "\"DeadLettered\"")
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck(Depth, FirstResponderFamily.Queues, FirstResponderSeverity.Alert,
                                FirstResponderComparison.AtOrAbove, 10000, "count",
                                "A message queue is deep",
                                "The number of messages a queue of a tenant and model held at its last sample in the window. Work in it is waiting longer than usual."),
                            m => m.Of("depth")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck(Requeued, FirstResponderFamily.Queues, FirstResponderSeverity.Alert,
                                FirstResponderComparison.Above, 0, "count",
                                "Messages were returned to their queue",
                                "The number of messages the nodes returned to the head of a queue in the window after a failure. They are tried again until they succeed."),
                            m => m.Of("requeued")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck(DeadLettered, FirstResponderFamily.Queues,
                                FirstResponderSeverity.Alert,
                                FirstResponderComparison.Above, 0, "count",
                                "Messages were dead lettered",
                                "The number of messages of a queue written to the dead letter table in the window. They are not processed until an operator replays them."),
                            m => m.Of("deadLettered")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck(Stalled, FirstResponderFamily.Queues, FirstResponderSeverity.Alert,
                                FirstResponderComparison.Above, 0, "count",
                                "A message queue is not draining",
                                "The number of messages a queue held at its last sample in the window where no node processed any of its messages in the whole window."),
                            m => m.Of("processed") is 0 ? m.Of("depth") : null)
                    ])
            ], false);
        }
    }
}