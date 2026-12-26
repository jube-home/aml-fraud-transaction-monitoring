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
using System.Globalization;
using System.Threading;
using Jube.Migrations.Upgrade;
using log4net;
using Npgsql;

namespace Jube.App.Code
{
    public static class PlatformHoldBoot
    {
        public const int DefaultPollMilliseconds = 2000;

        public static bool Disabled(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            return int.TryParse(dynamicEnvironment.AppSettings("PlatformHoldPollMilliseconds"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var milliseconds) && milliseconds <= 0;
        }

        public static int PollMilliseconds(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            return int.TryParse(dynamicEnvironment.AppSettings("PlatformHoldPollMilliseconds"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var milliseconds) && milliseconds > 0
                ? milliseconds
                : DefaultPollMilliseconds;
        }

        public static bool ReadHeld(string connectionString)
        {
            try
            {
                using var connection = new NpgsqlConnection(connectionString);
                connection.Open();

                using var command = new NpgsqlCommand("select \"Held\" from \"PlatformHold\" order by \"Id\" limit 1",
                    connection);

                return command.ExecuteScalar() is true;
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                return false;
            }
        }

        public static bool Migrates(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            return "True".Equals(dynamicEnvironment.AppSettings("EnableMigration"),
                StringComparison.OrdinalIgnoreCase);
        }

        public static void WaitUnlessMigrating(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            if (Migrates(dynamicEnvironment))
            {
                return;
            }

            WaitUntilSchemaCurrent(dynamicEnvironment, log);
            WaitUntilReleased(dynamicEnvironment, log);
        }

        public static void WaitUntilSchemaCurrent(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            if (Disabled(dynamicEnvironment))
            {
                return;
            }

            using var shutdown = new CancellationTokenSource();

            AppDomain.CurrentDomain.ProcessExit += Cancel;

            try
            {
                var wait = new SchemaCurrentWait(
                    new AppliedMigrationVersionReader(dynamicEnvironment.AppSettings("ConnectionString")),
                    TimeProvider.System, log);

#pragma warning disable VSTHRD002
                wait.WaitAsync(MigrationVersions.HighestDeclared(),
                        TimeSpan.FromMilliseconds(PollMilliseconds(dynamicEnvironment)), shutdown.Token).GetAwaiter()
                    .GetResult();
#pragma warning restore VSTHRD002
            }
            finally
            {
                AppDomain.CurrentDomain.ProcessExit -= Cancel;
            }

            return;

            void Cancel(object sender, EventArgs e)
            {
                // ReSharper disable once AccessToDisposedClosure
                shutdown.Cancel();
            }
        }

        public static void MigrateThenWait(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            Action migrate, ILog log)
        {
            if (!Migrates(dynamicEnvironment))
            {
                return;
            }

            migrate();
            WaitUntilReleased(dynamicEnvironment, log);
        }

        public static void WaitUntilReleased(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            if (Disabled(dynamicEnvironment))
            {
                return;
            }

            using var shutdown = new CancellationTokenSource();

            AppDomain.CurrentDomain.ProcessExit += Cancel;

            try
            {
                WaitUntilReleased(dynamicEnvironment.AppSettings("ConnectionString"),
                    PollMilliseconds(dynamicEnvironment), log, shutdown.Token);
            }
            finally
            {
                AppDomain.CurrentDomain.ProcessExit -= Cancel;
            }

            return;

            void Cancel(object sender, EventArgs e)
            {
                // ReSharper disable once AccessToDisposedClosure
                shutdown.Cancel();
            }
        }

        public static void WaitUntilReleased(string connectionString, int pollMilliseconds, ILog log,
            CancellationToken token)
        {
            if (!ReadHeldOrNotHeld(connectionString, log))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn(
                    "The node is waiting on the platform hold and has started nothing. It continues when the platform is released.");
            }

            while (!token.IsCancellationRequested)
            {
                if (token.WaitHandle.WaitOne(pollMilliseconds))
                {
                    break;
                }

                try
                {
                    if (!ReadHeld(connectionString))
                    {
                        break;
                    }
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"The platform hold could not be read while waiting ({e.GetType().Name}); still waiting.");
                    }
                }
            }

            if (log.IsInfoEnabled)
            {
                log.Info(token.IsCancellationRequested
                    ? "The node stopped waiting on the platform hold because it is shutting down."
                    : "The platform hold is released. The node continues to start.");
            }
        }

        private static bool ReadHeldOrNotHeld(string connectionString, ILog log)
        {
            try
            {
                return ReadHeld(connectionString);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"The platform hold could not be read at boot ({e.GetType().Name}); treating the platform as not held.");
                }

                return false;
            }
        }
    }
}