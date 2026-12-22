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
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Migrations.ArchiveKeyUpgrade
{
    public sealed class ArchiveKeyUpgradeRunner(
        string connectionString,
        Action<string> log,
        int batchSize = 10_000,
        Action<int> walkBatchCommitted = null,
        CancellationToken token = default)
    {
        public const int DefaultBatchSize = 10_000;

        public async Task RunAsync()
        {
            await using var session = new ArchiveKeyUpgradeSession(connectionString, batchSize, log,
                walkBatchCommitted, token);

            await session.OpenAsync().ConfigureAwait(false);

            session.Log(
                "starting. This walks the whole of Archive once, can be interrupted and resumes where it stopped.");

            await new ArchiveKeyUpgradeSchema(session).RunAsync().ConfigureAwait(false);
            await new ArchiveKeyUpgradeLookupIndexes(session).RunAsync().ConfigureAwait(false);
            await new ArchiveKeyUpgradeIdentity(session).RunAsync().ConfigureAwait(false);

            await new ArchiveKeyUpgradeExpressionIndexes(session).FlagAsync().ConfigureAwait(false);

            var backfill = new ArchiveKeyUpgradeBackfill(session);
            await backfill.SeedAsync().ConfigureAwait(false);
            await backfill.WalkAsync().ConfigureAwait(false);
            await backfill.SampleAsync().ConfigureAwait(false);

            await session.ExecuteAsync("ANALYZE \"ArchiveKey\"").ConfigureAwait(false);
            await session.ExecuteAsync("ANALYZE \"ArchiveKeyReindex\"").ConfigureAwait(false);

            session.Log("finished.");
        }
    }
}