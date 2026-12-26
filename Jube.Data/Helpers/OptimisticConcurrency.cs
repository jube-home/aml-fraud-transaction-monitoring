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
using Jube.Data.Helpers.Exceptions;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Helpers
{
    public static class OptimisticConcurrency
    {
        private static bool HasRequiredVersion<T>()
        {
            return typeof(T).GetProperty("Version")?.PropertyType == typeof(int);
        }

        private static Task<int> ClaimRequiredVersionAsync<T>(DbContext dbContext, int id, int expected,
            CancellationToken token) where T : class
        {
            return dbContext.GetTable<T>()
                .Where(w => Sql.Property<int>(w, "Id") == id && Sql.Property<int>(w, "Version") == expected)
                .Set(s => Sql.Property<int>(s, "Version"), expected + 1)
                .UpdateAsync(token);
        }

        private static Task<int> ClaimNullableVersionAsync<T>(DbContext dbContext, int id, int? expected,
            CancellationToken token) where T : class
        {
            var table = dbContext.GetTable<T>();

            var row = expected is { } expectedVersion
                ? table.Where(w => Sql.Property<int>(w, "Id") == id
                                   && Sql.Property<int?>(w, "Version") == expectedVersion)
                : table.Where(w => Sql.Property<int>(w, "Id") == id
                                   && Sql.Property<int?>(w, "Version") == null);

            return row
                .Set(s => Sql.Property<int?>(s, "Version"), expected.GetValueOrDefault() + 1)
                .UpdateAsync(token);
        }

        private static Task<int?> StoredVersionAsync<T>(DbContext dbContext, int id,
            CancellationToken token) where T : class
        {
            var row = dbContext.GetTable<T>().Where(w => Sql.Property<int>(w, "Id") == id);

            if (HasRequiredVersion<T>())
            {
                return row.Select(s => (int?)Sql.Property<int>(s, "Version"))
                    .FirstOrDefaultAsync(token);
            }

            return row.Select(s => Sql.Property<int?>(s, "Version"))
                .FirstOrDefaultAsync(token);
        }

        public static void Verify(int? suppliedVersion, int? currentVersion)
        {
            if (suppliedVersion.GetValueOrDefault() > 0 && suppliedVersion != currentVersion)
            {
                throw new VersionConflictException(suppliedVersion, currentVersion);
            }
        }

        public static async Task ClaimAsync<T>(DbContext dbContext, int id, int? suppliedVersion,
            int? currentVersion, CancellationToken token) where T : class
        {
            if (dbContext.Transaction is null)
            {
                throw new InvalidOperationException("A version claim must run inside a transaction.");
            }

            Verify(suppliedVersion, currentVersion);

            var claimed = HasRequiredVersion<T>()
                ? await ClaimRequiredVersionAsync<T>(dbContext, id, currentVersion.GetValueOrDefault(), token)
                    .ConfigureAwait(false)
                : await ClaimNullableVersionAsync<T>(dbContext, id, currentVersion, token).ConfigureAwait(false);

            if (claimed > 0)
            {
                return;
            }

            var latest = await StoredVersionAsync<T>(dbContext, id, token).ConfigureAwait(false);

            throw new VersionConflictException(
                suppliedVersion.GetValueOrDefault() > 0 ? suppliedVersion : currentVersion, latest);
        }
    }
}