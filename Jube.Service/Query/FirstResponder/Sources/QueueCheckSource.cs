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

using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderBackgroundQueueObservationsQuery;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery.Models;
using Jube.Dto.Options;
using Jube.Engine.Observability;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public sealed class QueueCheckSource : IFirstResponderCheckSource
    {
        public const string Source = "Queues";
        public const string Depth = "Queues.Depth";
        public const string Dropped = "Queues.Dropped";
        public const string OldestMinutes = "Queues.OldestMinutes";
        public const string ProcessOutboxDead = "Queues.ProcessOutboxDead";
        public const string AmqpBacklogWithoutConsumer = "Queues.AmqpBacklogWithoutConsumer";
        public const string ConnectionPoolBusyShare = "Queues.ConnectionPoolBusyShare";

        private const string AmqpPrefix = "AMQP:";

        private static readonly IReadOnlyList<FirstResponderCheck> checks =
        [
            Alert(Depth, FirstResponderComparison.AtOrAbove, 10000, "count",
                "A background queue is deep",
                "The number of items a background queue held at its last sample in the window. Ten thousand is the platform's own default for logging a queue as deep; work in it is waiting longer than usual."),
            Alert(Dropped, FirstResponderComparison.Above, 0, "count",
                "A background queue dropped work",
                "The number of items a background queue dropped in the window because it was full. Dropped work is lost."),
            Alert(OldestMinutes, FirstResponderComparison.Above, 15, "minutes",
                "Work has been waiting in a queue for a long time",
                "The longest any item had been waiting in a background queue at a sample in the window."),
            Alert(ProcessOutboxDead, FirstResponderComparison.Above, 0, "count",
                "Process launches are dead in the outbox",
                "The number of process outbox rows that were Dead at the last sample in the window. A dead row is a process launch that was lost; it is never retried."),
            Alert(AmqpBacklogWithoutConsumer, FirstResponderComparison.Above, 0, "count",
                "An AMQP queue has messages and no consumer",
                "The number of messages an AMQP queue held at its last sample in the window while it had no consumer, so nothing was draining it."),
            Alert(ConnectionPoolBusyShare, FirstResponderComparison.Above, 90, "percent",
                "The database connection pool is nearly exhausted",
                "The most database connections a node had in use at a sample in the window as a share of the most its pool allows. At the limit, requests wait for a connection."),
            FirstResponderSourceChecks.Freshness(Source, FirstResponderFamily.Queues, "background queue counters"),
            FirstResponderSourceChecks.Failed(Source, FirstResponderFamily.Queues, "background queues")
        ];

        public string Name => Source;

        public IReadOnlyList<FirstResponderCheck> Checks => checks;

        public static IReadOnlyList<FirstResponderObservation> Observe(
            IEnumerable<GetFirstResponderBackgroundQueueObservationsQueryDto> rows)
        {
            var observations = new List<FirstResponderObservation>();

            foreach (var instance in rows.GroupBy(g => g.Instance))
            {
                var byQueue = instance.GroupBy(g => g.Queue).ToDictionary(g => g.Key, g => g.First());

                foreach (var row in byQueue.Values)
                {
                    var subject = $"{row.Instance} / {row.Queue}";

                    if (row.Queue == BackgroundQueueFlush.OutboxDead)
                    {
                        Add(observations, ProcessOutboxDead, subject, row.DepthLatest, row.Samples);

                        continue;
                    }

                    if (BackgroundQueueFlush.IsGauge(row.Queue))
                    {
                        continue;
                    }

                    Add(observations, Depth, subject, row.DepthLatest, row.Samples);
                    Add(observations, Dropped, subject, row.Dropped, row.Samples);
                    Add(observations, OldestMinutes, subject, row.OldestMillisecondsMaximum / 60000d, row.Samples);

                    if (row.Queue.StartsWith(AmqpPrefix, StringComparison.Ordinal)
                        && byQueue.TryGetValue(row.Queue + BackgroundQueueFlush.ConsumersSuffix, out var consumers)
                        && consumers.DepthLatest is not null)
                    {
                        Add(observations, AmqpBacklogWithoutConsumer, subject,
                            consumers.DepthLatest.Value > 0 ? 0 : row.DepthLatest, row.Samples);
                    }
                }

                if (!byQueue.TryGetValue(BackgroundQueueFlush.PoolBusy, out var busy)
                    || !byQueue.TryGetValue(BackgroundQueueFlush.PoolMaximum, out var maximum))
                {
                    continue;
                }

                var share = FirstResponderEvaluator.Share(busy.DepthMaximum, maximum.DepthMaximum);

                Add(observations, ConnectionPoolBusyShare, instance.Key, double.IsNaN(share) ? null : share,
                    busy.Samples);
            }

            return observations;
        }

        public async Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            var rows = await new GetFirstResponderBackgroundQueueObservationsQuery(dbContext)
                .ExecuteAsync(window.From, window.To, token).ConfigureAwait(false);

            var last = await new GetFirstResponderLastSampleDateQuery(dbContext)
                .ExecuteAsync(FirstResponderSampledTable.BackgroundQueuePerformanceCounter, window.To, token)
                .ConfigureAwait(false);

            var observations = new List<FirstResponderObservation>(Observe(rows));
            var freshness = FirstResponderSourceChecks.FreshnessObservation(Source, last.LastSampleDate, window, true);

            if (freshness is not null)
            {
                observations.Add(freshness);
            }

            return observations;
        }

        private static FirstResponderCheck Alert(string key, FirstResponderComparison comparison, double threshold,
            string unit, string title, string meaning)
        {
            return new FirstResponderCheck(key, FirstResponderFamily.Queues, FirstResponderSeverity.Alert, comparison,
                threshold, unit, title, meaning);
        }

        private static void Add(List<FirstResponderObservation> observations, string key, string subject,
            double? value, long samples)
        {
            if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            {
                return;
            }

            observations.Add(new FirstResponderObservation(key, subject, value.Value, samples));
        }
    }
}
