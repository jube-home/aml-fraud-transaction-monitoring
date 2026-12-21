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
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class AskJoobyBenchmarkAskResultRepository(DbContext dbContext)
    {
        private const int MaximumTake = 2000;

        public async Task<AskJoobyBenchmarkAskResult> InsertAsync(AskJoobyBenchmarkAskResult model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<List<AskJoobyBenchmarkAskResult>> GetByInstanceAsync(long instanceId, short? areaId, bool? passed,
            int take, CancellationToken token = default)
        {
            var clamped = Math.Clamp(take, 1, MaximumTake);
            short? passedFlag = passed is null ? null : passed.Value ? (short)1 : (short)0;

            return dbContext.AskJoobyBenchmarkAskResult
                .Where(w => w.AskJoobyBenchmarkInstanceId == instanceId
                            && (areaId == null || w.AreaId == areaId)
                            && (passedFlag == null || w.Passed == passedFlag))
                .OrderBy(o => o.AskId).ThenBy(o => o.Repeat).Take(clamped).ToListAsync(token);
        }

        public Task<List<AskJoobyBenchmarkAskResult>> GetAllByInstanceAsync(long instanceId,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkAskResult.Where(w => w.AskJoobyBenchmarkInstanceId == instanceId)
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public async Task<Dictionary<long, HashSet<string>>> GetScoredAskIdsAsync(IReadOnlyCollection<long> instanceIds,
            CancellationToken token = default)
        {
            var rows = await dbContext.AskJoobyBenchmarkAskResult
                .Where(w => instanceIds.Contains(w.AskJoobyBenchmarkInstanceId) && w.ErrorKindId == 0)
                .Select(s => new { s.AskJoobyBenchmarkInstanceId, s.AskId }).Distinct().ToListAsync(token)
                .ConfigureAwait(false);

            return rows.GroupBy(g => g.AskJoobyBenchmarkInstanceId)
                .ToDictionary(g => g.Key, g => g.Select(s => s.AskId).ToHashSet(StringComparer.Ordinal));
        }

        public Task<int> CountByInstanceAsync(long instanceId, CancellationToken token = default)
        {
            return dbContext.AskJoobyBenchmarkAskResult.CountAsync(w => w.AskJoobyBenchmarkInstanceId == instanceId,
                token);
        }
    }
}