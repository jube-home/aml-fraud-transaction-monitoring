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

using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Query.CreateGraphEdgeEventPartitionQuery;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Query.DropGraphEdgeEventPartitionQuery;
using Jube.Data.Query.GetGraphEdgeEventPartitionsQuery;
using Jube.Service.Query.Graph.Jobs.Models;
using log4net;

namespace Jube.Service.Query.Graph.Jobs
{
    public sealed class GraphRetentionJob(
        ConnectionStringSource connectionString,
        string? migrationConnectionString,
        ILog log,
        int retentionDays)
    {
        public const int MonthsAhead = 3;
        public const int PurgeChunkSize = 10000;

        public async Task<GraphRetentionResult> RunOnceAsync(CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(
                string.IsNullOrWhiteSpace(migrationConnectionString)
                    ? (string)connectionString
                    : migrationConnectionString);
            var created = 0;
            var dropped = 0;
            Exception? failure = null;
            var month = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            for (var ahead = 0; ahead <= MonthsAhead; ahead++)
            {
                var from = month.AddMonths(ahead);
                var to = from.AddMonths(1);
                var name = PartitionName(from);

                try
                {
                    if (await new CreateGraphEdgeEventPartitionQuery(dbContext).ExecuteAsync(name, from, to, token)
                            .ConfigureAwait(false))
                    {
                        created++;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failure = ex;
                    log.Error($"GraphRetentionJob: creating the partition {name} failed.", ex);
                }
            }

            var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
            var partitions = await new GetGraphEdgeEventPartitionsQuery(dbContext).ExecuteAsync(token)
                .ConfigureAwait(false);

            foreach (var name in partitions)
            {
                if (!TryParseMonth(name, out var start) || start.AddMonths(1) >= cutoff)
                {
                    continue;
                }

                await new DropGraphEdgeEventPartitionQuery(dbContext).ExecuteAsync(name, token).ConfigureAwait(false);
                dropped++;
            }

            await ChunkedPurge.DeleteOlderThanAsync<GraphEdgeEvent, long>(dbContext, e => e.OccurredDate < cutoff,
                    e => e.Id, ids => e => e.OccurredDate < cutoff && ids.Contains(e.Id), PurgeChunkSize, token)
                .ConfigureAwait(false);

            if (log.IsInfoEnabled && (created > 0 || dropped > 0))
            {
                log.Info($"GraphRetentionJob: partitions created {created}, dropped {dropped}.");
            }

            return new GraphRetentionResult(created, dropped, failure);
        }

        public static string PartitionName(DateTime monthStart)
        {
            return "GraphEdgeEvent_" + monthStart.ToString("yyyyMM", CultureInfo.InvariantCulture);
        }

        private static bool TryParseMonth(string name, out DateTime start)
        {
            start = default;
            const string prefix = "GraphEdgeEvent_";

            return name.StartsWith(prefix, StringComparison.Ordinal) && DateTime.TryParseExact(name[prefix.Length..],
                "yyyyMM", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out start);
        }
    }
}