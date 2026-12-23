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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code.Models;
using Jube.App.Middlewares;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query;
using Jube.Data.Repository;
using log4net;

namespace Jube.App.Code
{
    public sealed class PlatformHoldMonitor(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs,
        Func<int> requestsInFlight = null,
        Func<DateTime> utcNow = null)
    {
        public const string JobName = "PlatformHoldMonitor:Poll";
        public const int HeartbeatSeconds = EngineInstanceLiveness.ToleranceMinutes * 60 / 4;
        private const int StoppedMarkTimeoutSeconds = 5;

        public static readonly IReadOnlySet<string> ExemptJobNames = new HashSet<string>(StringComparer.Ordinal)
        {
            JobName,
            "DynamicEnvironmentRefreshService:Refresh"
        };

        private readonly Func<int> requests =
            requestsInFlight ?? (() => RequestTrackingMiddleware.HoldRelevantRequests);

        private readonly Func<DateTime> clock = utcNow ?? (() => DateTime.UtcNow);
        private DateTime lastWrittenAt;
        private bool? lastApplied;
        private bool readFailing;
        private bool writeFailing;
        private PlatformHoldNodeReport lastWritten;
        private string lastWrittenConnectionString;

        public async Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("PlatformHoldMonitor:Poll");

            if (PlatformHoldBoot.Disabled(dynamicEnvironment))
            {
                if (log.IsInfoEnabled)
                {
                    log.Info(
                        "PlatformHoldMonitor: PlatformHoldPollMilliseconds is 0 or less, so the platform hold is not monitored on this node.");
                }

                return;
            }

            var instance = Dns.GetHostName();

            try
            {
                await BackgroundJobLoop.RunThroughPlatformHoldAsync(job,
                        () => TimeSpan.FromMilliseconds(Milliseconds()),
                        async (run, cycle) =>
                            run.Items(await PollOnceAsync(instance, cycle).ConfigureAwait(false) ? 1 : 0),
                        log, token)
                    .ConfigureAwait(false);
            }
            finally
            {
                await MarkStoppedAsync(instance).ConfigureAwait(false);
            }
        }

        public async Task MarkStoppedAsync(string instance)
        {
            if (lastWrittenConnectionString is null)
            {
                return;
            }

            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(StoppedMarkTimeoutSeconds));

                await using var writeContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"));

                await new PlatformHoldNodeRepository(writeContext)
                    .MarkStoppedAsync(instance, clock(), timeout.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"PlatformHoldMonitor: the node could not mark itself stopped ({ex.GetType().Name}); it will be ignored once it has not reported for {EngineInstanceLiveness.ToleranceMinutes} minutes.");
                }
            }
        }

        public async Task<bool> PollOnceAsync(string instance, CancellationToken token = default)
        {
            PlatformHold row;

            var connectionString = dynamicEnvironment.AppSettings("ConnectionString");

            try
            {
                await using var readContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(
                    connectionString);

                row = await new PlatformHoldRepository(readContext).GetAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (!readFailing && log.IsWarnEnabled)
                {
                    log.Warn(
                        $"PlatformHoldMonitor: the platform hold could not be read ({ex.GetType().Name}); keeping the last known state.");
                }

                readFailing = true;

                return false;
            }

            readFailing = false;

            var held = row?.Held ?? false;

            if (lastApplied != held)
            {
                PlatformHoldGate.Set(held);
                lastApplied = held;
            }

            var report = Build(row?.Version ?? 0, held);

            if (report == lastWritten && string.Equals(connectionString, lastWrittenConnectionString,
                    StringComparison.Ordinal) && clock() - lastWrittenAt < TimeSpan.FromSeconds(HeartbeatSeconds))
            {
                return false;
            }

            try
            {
                await using var writeContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(
                    connectionString);

                await new PlatformHoldNodeRepository(writeContext).UpsertAsync(new PlatformHoldNode
                {
                    Instance = instance,
                    AppliedVersion = report.AppliedVersion,
                    Held = report.Held,
                    InvokeInFlight = report.InvokeInFlight,
                    JobsRunning = report.JobsRunning,
                    RequestsInFlight = report.RequestsInFlight,
                    Quiesced = report.Quiesced,
                    Stopped = false
                }, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (!writeFailing && log.IsWarnEnabled)
                {
                    log.Warn(
                        $"PlatformHoldMonitor: the node report could not be written ({ex.GetType().Name}); it will be tried again.");
                }

                writeFailing = true;

                return false;
            }

            writeFailing = false;
            lastWritten = report;
            lastWrittenConnectionString = connectionString;
            lastWrittenAt = clock();

            return true;
        }

        public PlatformHoldNodeReport Build(int appliedVersion, bool held)
        {
            if (!held)
            {
                return new PlatformHoldNodeReport(appliedVersion, false, 0, 0, 0);
            }

            return new PlatformHoldNodeReport(appliedVersion, true, PlatformHoldGate.Snapshot().InvocationsInFlight,
                JobsRunning(), requests());
        }

        private int JobsRunning()
        {
            var running = backgroundJobs.All.Where(w => !ExemptJobNames.Contains(w.Name)).Sum(s => s.RunsInFlight);

            return Math.Max(0, running - PlatformHoldGate.Snapshot().ParkedInRun);
        }

        private int Milliseconds()
        {
            return PlatformHoldBoot.PollMilliseconds(dynamicEnvironment);
        }
    }
}