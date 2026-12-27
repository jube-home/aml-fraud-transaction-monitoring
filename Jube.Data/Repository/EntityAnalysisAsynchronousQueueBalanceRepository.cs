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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class EntityAnalysisAsynchronousQueueBalanceRepository(DbContext dbContext)
    {
        private IQueryable<EntityAnalysisAsynchronousQueueBalance> BuildFilteredQuery(DateTime? from, DateTime? to,
            double? samplePercentage)
        {
            var query = dbContext.EntityAnalysisAsynchronousQueueBalance.AsQueryable();

            if (from is { } fromValue)
            {
                query = query.Where(w => w.CreatedDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.CreatedDate <= toValue);
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<EntityAnalysisAsynchronousQueueBalance> ApplySort(
            IQueryable<EntityAnalysisAsynchronousQueueBalance> query, string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "instance" => query.OrderByField(o => o.Instance, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "caseCreation" => query.OrderByField(o => o.CaseCreation, descending),
                "tagging" => query.OrderByField(o => o.Tagging, descending),
                "notification" => query.OrderByField(o => o.Notification, descending),
                "webhook" => query.OrderByField(o => o.Webhook, descending),
                "process" => query.OrderByField(o => o.Process, descending),
                "asynchronousInvoke" => query.OrderByField(o => o.AsynchronousInvoke, descending),
                "callback" => query.OrderByField(o => o.AsynchronousCallback, descending),
                "implicitAsyncOverdue" => query.OrderByField(o => o.AsynchronousImplicitAsyncOverdue, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }

        public async Task<IEnumerable<EntityAnalysisAsynchronousQueueBalance>> GetAsync(int take, DateTime? from,
            DateTime? to, double? samplePercentage, string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, samplePercentage);

            return await ApplySort(query, sortField, sortDirection).Take(take).ToListAsync(token);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, double? samplePercentage,
            CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, samplePercentage).CountAsync(token);
        }

        public async Task<EntityAnalysisAsynchronousQueueBalance> InsertAsync(
            EntityAnalysisAsynchronousQueueBalance model, CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }
    }
}