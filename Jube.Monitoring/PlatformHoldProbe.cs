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

using Npgsql;

namespace Jube.Monitoring
{
    public sealed class PlatformHoldProbe(Func<CancellationToken, Task<bool>> readHeld, Action<string> log)
    {
        private readonly Lock sync = new();
        private bool failing;
        private bool held;

        public bool Held
        {
            get
            {
                lock (sync)
                {
                    return held;
                }
            }
        }

        public static PlatformHoldProbe ForConnectionString(string connectionString, Action<string> log)
        {
            return new PlatformHoldProbe(token => ReadHeldAsync(connectionString, token), log);
        }

        public async Task<bool> IsHeldAsync(CancellationToken token)
        {
            bool now;

            try
            {
                now = await readHeld(token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                now = false;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                bool first;

                lock (sync)
                {
                    first = !failing;
                    failing = true;
                }

                if (first)
                {
                    log(
                        $"Jube.Monitoring could not read the platform hold ({e.GetType().Name}); keeping the previous answer.");
                }

                return Held;
            }

            lock (sync)
            {
                failing = false;

                if (now == held)
                {
                    return held;
                }

                held = now;
            }

            log(now
                ? "Jube.Monitoring: the platform is held; sampling writes are skipped until it is released."
                : "Jube.Monitoring: the platform is released; sampling writes resume.");

            return now;
        }

        private static async Task<bool> ReadHeldAsync(string connectionString, CancellationToken token)
        {
            // codeql[cs/local-not-disposed]
            var connection = new NpgsqlConnection(connectionString);

            await using (connection.ConfigureAwait(false))
            {
                await connection.OpenAsync(token).ConfigureAwait(false);

                // codeql[cs/local-not-disposed]
                var command = new NpgsqlCommand("select \"Held\" from \"PlatformHold\" order by \"Id\" limit 1",
                    connection);

                await using (command.ConfigureAwait(false))
                {
                    return await command.ExecuteScalarAsync(token).ConfigureAwait(false) is true;
                }
            }
        }
    }
}