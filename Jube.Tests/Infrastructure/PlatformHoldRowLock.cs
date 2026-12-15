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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Infrastructure
{
    public sealed class PlatformHoldRowLock : IAsyncDisposable
    {
        private static readonly SemaphoreSlim gate = new(1, 1);

        private readonly string connectionString;
        private int baselineVersion;

        private PlatformHoldRowLock(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public static async Task<PlatformHoldRowLock> EnterAsync(string connectionString)
        {
            await gate.WaitAsync();

            var held = new PlatformHoldRowLock(connectionString);

            try
            {
                await held.RestoreAsync(true);
            }
            catch
            {
                gate.Release();

                throw;
            }

            return held;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await RestoreAsync(false);
            }
            finally
            {
                gate.Release();
            }
        }

        private async Task RestoreAsync(bool capture)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

            var row = await dbContext.PlatformHold.OrderBy(o => o.Id).FirstAsync();

            if (capture)
            {
                baselineVersion = row.Version;

                return;
            }

            var id = row.Id;
            var baseline = baselineVersion;

            await dbContext.PlatformHoldVersion.Where(w => w.PlatformHoldId == id && w.Version > baseline)
                .DeleteAsync();

            await dbContext.PlatformHold.Where(w => w.Id == id)
                .Set(s => s.Held, false)
                .Set(s => s.Reason, (string?)null)
                .Set(s => s.Version, baseline)
                .UpdateAsync();
        }
    }
}