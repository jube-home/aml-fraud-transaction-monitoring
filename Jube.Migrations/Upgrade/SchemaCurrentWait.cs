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
using Jube.Migrations.Upgrade.Interfaces;
using log4net;
using Npgsql;

namespace Jube.Migrations.Upgrade
{
    public sealed class SchemaCurrentWait(IAppliedMigrationVersionReader reader, TimeProvider timeProvider, ILog log)
    {
        private async Task<bool> PollAsync(long version, TimeSpan poll, CancellationToken token)
        {
            DateTimeOffset? logged = null;

            while (!token.IsCancellationRequested)
            {
                if (await HoldsAsync(version, token).ConfigureAwait(false))
                {
                    if (logged.HasValue && log.IsInfoEnabled)
                    {
                        log.Info($"The database schema has reached version {version}. The node continues to start.");
                    }

                    return true;
                }

                var now = timeProvider.GetUtcNow();

                if (!logged.HasValue || now - logged.Value >= LogInterval)
                {
                    logged = now;

                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"The node does not migrate (EnableMigration is False) and the database schema has not reached version {version}, the newest migration of this build. It has started nothing and waits for the migrating node to finish.");
                    }
                }

                await Task.Delay(poll, token).ConfigureAwait(false);
            }

            return Stopped();
        }

        private async Task<bool> HoldsAsync(long version, CancellationToken token)
        {
            try
            {
                return await reader.HoldsAsync(version, token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is NpgsqlException or InvalidOperationException or TimeoutException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"The applied migration versions could not be read while waiting ({e.GetType().Name}); still waiting.");
                }

                return false;
            }
        }

        private bool Stopped()
        {
            if (log.IsInfoEnabled)
            {
                log.Info("The node stopped waiting for the database schema because it is shutting down.");
            }

            return false;
        }

        public static readonly TimeSpan LogInterval = TimeSpan.FromMinutes(1);

        public async Task<bool> WaitAsync(long version, TimeSpan poll, CancellationToken token)
        {
            try
            {
                return await PollAsync(version, poll, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return Stopped();
            }
        }
    }
}