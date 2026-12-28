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

using Jube.BackgroundJobs.PlatformHold;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using log4net;

namespace Jube.Engine.Observability
{
    public sealed class OpenTelemetryExcludeCache(
        Func<string> connectionString,
        ILog log,
        IBackgroundJobRegistry backgroundJobs = null)
    {
        private readonly IBackgroundJobRegistry jobs = backgroundJobs ?? new BackgroundJobRegistry();

        public OpenTelemetryExcludeCache(string connectionString, ILog log,
            IBackgroundJobRegistry backgroundJobs = null)
            : this(() => connectionString, log, backgroundJobs)
        {
        }

        public bool IsExcluded(string name)
        {
            return !string.IsNullOrEmpty(name) && excludedNames.Contains(name);
        }

        public void Apply(IEnumerable<string> names)
        {
            var refreshed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var name in names.Where(w => !string.IsNullOrEmpty(w)))
            {
                refreshed.Add(name);
            }

            excludedNames = refreshed;
        }

        public async Task RefreshAsync(CancellationToken token)
        {
            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString(), log);

            var repository = new OpenTelemetryExcludeRepository(dbContext);

            var rows = await repository.GetAllActiveAsync(token).ConfigureAwait(false);

            Apply([.. rows.Select(row => row.Name)]);
        }

        public async Task StartAsync(CancellationToken token)
        {
            var job = jobs.Register("OpenTelemetryExcludeCacheTask");

            while (!token.IsCancellationRequested)
            {
                // codeql[cs/missed-using-statement]
                BackgroundJobRun run = null;

                try
                {
                    await PlatformHoldGate.WaitAsync("OpenTelemetryExcludeCacheTask", token).ConfigureAwait(false);

                    run = job.Start();
                    await RefreshAsync(token).ConfigureAwait(false);
                    // codeql[cs/dispose-not-called-on-throw]
                    run.Dispose();
                    await Task.Delay(PollIntervalMilliseconds, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    run?.Failed(ex);
                    run?.Dispose();

                    log.Error($"OpenTelemetryExcludeCache: Could not refresh exclude list: {ex}. Waiting for retry.");

                    try
                    {
                        await Task.Delay(RetryDelayMilliseconds, token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
                finally
                {
                    run?.Dispose();
                }
            }
        }

        private const int PollIntervalMilliseconds = 60000;
        private const int RetryDelayMilliseconds = 5000;
        private volatile HashSet<string> excludedNames = [];
    }
}