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

using System.Linq;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Infrastructure
{
    public static class StaleTestSanctions
    {
        public const string InvokeSourceName = DatabaseFixture.DatabaseFixture.Prefix + "InvokeSource";
        public const string ReplaySourceName = DatabaseFixture.DatabaseFixture.Prefix + "ReplaySource";

        public static async Task RemoveAsync()
        {
            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(ModelScaffold.ConnectionString,
                    TestLog.NoOp);

            var sourceIds = await dbContext.SanctionEntrySource
                .Where(w => w.Name.StartsWith(InvokeSourceName) || w.Name.StartsWith(ReplaySourceName))
                .Select(s => s.Id)
                .ToListAsync()
                .ConfigureAwait(false);

            foreach (var sourceId in sourceIds)
            {
                await dbContext.SanctionEntry.Where(w => w.SanctionEntrySourceId == sourceId).DeleteAsync()
                    .ConfigureAwait(false);
                await dbContext.SanctionEntryImport.Where(w => w.SanctionEntrySourceId == sourceId).DeleteAsync()
                    .ConfigureAwait(false);
                await dbContext.SanctionEntrySource.Where(w => w.Id == sourceId).DeleteAsync()
                    .ConfigureAwait(false);
            }
        }
    }
}
