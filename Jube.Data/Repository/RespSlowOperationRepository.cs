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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Dto.Payload;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class RespSlowOperationRepository(DbContext dbContext)
    {
        public async Task<RespSlowOperation> InsertAsync(RespSlowOperation model, CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public async Task<IEnumerable<RespSlowOperation>> GetLastAsync(int take, DateTime? from, DateTime? to,
            string search, double? samplePercentage, string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, search, samplePercentage);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, string search, double? samplePercentage,
            CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, search, samplePercentage).CountAsync(token);
        }

        public async Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to, string search,
            double? samplePercentage, int statisticsCap, CancellationToken token = default)
        {
            var rows = await BuildFilteredQuery(from, to, search, samplePercentage)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap))
                .ToBoundedListAsync(dbContext, token: token).ConfigureAwait(false);

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["durationMicroseconds"] =
                [
                    .. rows.Where(w => w.DurationMicroseconds.HasValue)
                        .Select(s => (double)s.DurationMicroseconds!.Value)
                ]
            });
        }

        private IQueryable<RespSlowOperation> BuildFilteredQuery(DateTime? from, DateTime? to, string search,
            double? samplePercentage)
        {
            var query = dbContext.RespSlowOperation.AsQueryable();

            if (from is { } fromValue)
            {
                query = query.Where(w => w.OccurredDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.OccurredDate <= toValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowerSearch = search.ToLowerInvariant();

                query = query.Where(w =>
                    w.Command.ToLower().Contains(lowerSearch) ||
                    (w.CommandName != null && w.CommandName.ToLower().Contains(lowerSearch)) ||
                    (w.KeyName != null && w.KeyName.ToLower().Contains(lowerSearch)) ||
                    (w.ClientAddress != null && w.ClientAddress.ToLower().Contains(lowerSearch)) ||
                    (w.ClientName != null && w.ClientName.ToLower().Contains(lowerSearch)));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<RespSlowOperation> ApplySort(IQueryable<RespSlowOperation> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "respSlowLogId" => query.OrderByField(o => o.RespSlowLogId, descending),
                "durationMicroseconds" => query.OrderByField(o => o.DurationMicroseconds, descending),
                "command" => query.OrderByField(o => o.Command, descending),
                "commandName" => query.OrderByField(o => o.CommandName, descending),
                "keyName" => query.OrderByField(o => o.KeyName, descending),
                "clientAddress" => query.OrderByField(o => o.ClientAddress, descending),
                "clientName" => query.OrderByField(o => o.ClientName, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "occurredDate" => query.OrderByField(o => o.OccurredDate, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}