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
    public class FirstResponderThresholdVersionRepository(DbContext dbContext)
    {
        public Task<List<FirstResponderThresholdVersion>> GetByKeyOrderByVersionDescAsync(string key, int limit,
            CancellationToken token = default)
        {
            return dbContext.FirstResponderThresholdVersion
                .Where(w => w.Key == key)
                .OrderByDescending(o => o.Version)
                .Take(limit)
                .ToListAsync(token);
        }

        public Task<FirstResponderThresholdVersion> GetByKeyVersionAsync(string key, int version,
            CancellationToken token = default)
        {
            return dbContext.FirstResponderThresholdVersion
                .Where(w => w.Key == key && w.Version == version)
                .FirstOrDefaultAsync(token);
        }

        public async Task<int> GetLastVersionByKeyAsync(string key, CancellationToken token = default)
        {
            var latest = await dbContext.FirstResponderThresholdVersion
                .Where(w => w.Key == key)
                .Select(s => (int?)s.Version)
                .MaxAsync(token).ConfigureAwait(false);

            return latest ?? 0;
        }

        public async Task<Dictionary<string, int>> GetLastVersionsAsync(CancellationToken token = default)
        {
            var rows = await dbContext.FirstResponderThresholdVersion
                .GroupBy(g => g.Key)
                .Select(g => new { g.Key, Latest = g.Max(m => m.Version) })
                .ToListAsync(token).ConfigureAwait(false);

            return rows.ToDictionary(r => r.Key, r => r.Latest, StringComparer.Ordinal);
        }

        public Task InsertAsync(FirstResponderThresholdVersion model, CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;

            return dbContext.InsertAsync(model, token: token);
        }
    }
}
