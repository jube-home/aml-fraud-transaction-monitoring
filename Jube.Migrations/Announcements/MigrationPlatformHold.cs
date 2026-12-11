/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Jube.Data.Context;
using Jube.Data.Query;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Migrations.Announcements.Exceptions;
using log4net;

namespace Jube.Migrations.Announcements
{
    public sealed class MigrationPlatformHold(
        string connectionString,
        ILog log,
        Action<string> announce,
        TimeSpan? drainWait = null,
        TimeSpan? pollInterval = null)
    {
        private const string User = "Administrator";
        private static readonly TimeSpan reportInterval = TimeSpan.FromSeconds(10);
        private readonly TimeSpan drain = drainWait ?? TimeSpan.FromMinutes(2);
        private readonly TimeSpan poll = pollInterval ?? TimeSpan.FromSeconds(1);

        public void Run(string reason, Func<bool> outstanding, Action migrate, Func<bool> carriedOn = null)
        {
#pragma warning disable VSTHRD002
            using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString, log);
            var holds = new PlatformHoldRepository(dbContext);
            var hold = ReadHold(holds);
            var ours = hold.Held && hold.Reason == reason;

            if (!ours && !outstanding())
            {
                return;
            }

            UnderHold(dbContext, holds, hold, reason, () =>
            {
                migrate();

                if (outstanding())
                {
                    throw new MigrationPlatformHoldException("Verification failed: there is still data to move.");
                }
            }, carriedOn);
#pragma warning restore VSTHRD002
        }

        private static Data.Poco.PlatformHold ReadHold(PlatformHoldRepository holds)
        {
#pragma warning disable VSTHRD002
            return holds.GetAsync().GetAwaiter().GetResult() ??
                   throw new MigrationPlatformHoldException("The platform hold switch has no row.");
#pragma warning restore VSTHRD002
        }

        private void UnderHold(DbContext dbContext, PlatformHoldRepository holds, Data.Poco.PlatformHold hold,
            string reason, Action work, Func<bool> carriedOn = null)
        {
#pragma warning disable VSTHRD002
            var ours = hold.Held && hold.Reason == reason;

            if (!hold.Held)
            {
                if (holds.SetAsync(true, reason, hold.Version, User).GetAwaiter().GetResult() !=
                    PlatformHoldWriteOutcome.Written)
                {
                    throw new MigrationPlatformHoldException(
                        "The platform hold was changed while it was being engaged. Start the node again.");
                }

                ours = true;
                announce($"engaged the platform hold: {reason}.");
            }

            try
            {
                var version = holds.GetAsync().GetAwaiter().GetResult().Version;

                WaitForDrain(new PlatformHoldNodeRepository(dbContext), version);

                work();
            }
            catch (Exception)
            {
                announce(
                    "failed and the platform is left held. Correct the cause and start this node again with EnableMigration=True. Do not release the hold until the migration has completed.");

                throw;
            }

            if (!ours)
            {
                announce("finished. The platform hold was engaged by someone else and is left held for them to release.");

                return;
            }

            if (carriedOn?.Invoke() == true)
            {
                announce("finished. The platform hold is left held for the migration that follows to release.");

                return;
            }

            var current = holds.GetAsync().GetAwaiter().GetResult();

            if (current is not { Held: true } || current.Reason != reason)
            {
                return;
            }

            announce(
                "releasing the platform hold it engaged. Nodes of an older build must already be stopped: they cannot read what has been moved.");

            if (holds.SetAsync(false, reason, current.Version, User).GetAwaiter().GetResult() !=
                PlatformHoldWriteOutcome.Written)
            {
                throw new MigrationPlatformHoldException(
                    "The platform hold was changed while it was being released and is left as it is.");
            }
#pragma warning restore VSTHRD002
        }

        private void WaitForDrain(PlatformHoldNodeRepository nodes, int version)
        {
            var waited = Stopwatch.StartNew();
            var reported = TimeSpan.MinValue;

            while (true)
            {
                var cutoff = EngineInstanceLiveness.CutoffFrom(DateTime.UtcNow);
#pragma warning disable VSTHRD002
                var busy = nodes.GetOrderByInstanceAsync().GetAwaiter().GetResult()
#pragma warning restore VSTHRD002
                    .Where(w => !w.Stopped && w.ReportedDate > cutoff &&
                                !(w.Quiesced && w.AppliedVersion >= version))
                    .Select(s =>
                        $"{s.Instance} (held {s.Held}, applied version {s.AppliedVersion} of {version}, invocations {s.InvokeInFlight}, jobs {s.JobsRunning}, requests {s.RequestsInFlight})")
                    .ToList();

                if (busy.Count == 0)
                {
                    return;
                }

                if (waited.Elapsed >= drain)
                {
                    var warning =
                        $"still not drained after {drain.TotalSeconds:F0} seconds, carrying on with the migration. Reported by: {string.Join("; ", busy)}.";

                    log.Warn(warning);
                    announce(warning);

                    return;
                }

                if (reported == TimeSpan.MinValue || waited.Elapsed - reported >= reportInterval)
                {
                    announce($"waiting on drain: {string.Join("; ", busy)}.");
                    reported = waited.Elapsed;
                }

                Thread.Sleep(poll);
            }
        }
    }
}
