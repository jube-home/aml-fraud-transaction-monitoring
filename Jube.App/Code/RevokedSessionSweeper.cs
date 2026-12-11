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

using Jube.BackgroundJobs.Interfaces;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code.Interfaces;
using Jube.Data.Context;
using Jube.Data.Security;
using Jube.BackgroundJobs;
using log4net;

namespace Jube.App.Code
{
    public sealed class RevokedSessionSweeper(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IEnumerable<IRevocableConnectionRegistry> registries,
        IBackgroundJobRegistry backgroundJobs)
    {
        public bool Prepare()
        {
            return IntervalValue() > 0;
        }

        public Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("RevokedSessionSweeper:Sweep");
            var window = ComputeWindow(dynamicEnvironment.AppSettings("RevokedSessionCheckInterval"), IntervalValue());

            return BackgroundJobLoop.RunAsync(job, window, window, async (run, cancellationToken) =>
            {
                try
                {
                    var aborted = await SweepAsync(cancellationToken).ConfigureAwait(false);

                    run.Items(aborted);

                    if (aborted == 0)
                    {
                        run.Skipped();
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException ||
                                           !cancellationToken.IsCancellationRequested)
                {
                    run.Failed(ex);
                    log.Error("RevokedSessionSweeper: could not check open connections.", ex);
                }
            }, log, null, token);
        }

        private int IntervalValue()
        {
            return int.TryParse(dynamicEnvironment.AppSettings("RevokedSessionCheckIntervalValue"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : 0;
        }

        private static TimeSpan ComputeWindow(string interval, int intervalValue)
        {
            return interval switch
            {
                "s" => TimeSpan.FromSeconds(intervalValue),
                "n" => TimeSpan.FromMinutes(intervalValue),
                "h" => TimeSpan.FromHours(intervalValue),
                _ => TimeSpan.FromDays(intervalValue)
            };
        }

        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            var connectionsBySession = registries
                .SelectMany(registry => registry.Tracked()
                    .Where(t => !string.IsNullOrEmpty(t.UserName))
                    .Select(t => (Registry: registry, Connection: t)))
                .GroupBy(c => (c.Connection.UserName, c.Connection.IssuedMilliseconds))
                .ToList();

            if (connectionsBySession.Count == 0)
            {
                return 0;
            }

            var aborted = 0;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var userNames = connectionsBySession.Select(session => session.Key.UserName).Distinct().ToList();
            var sessionStates = await TokenValidity.GetSessionStatesAsync(dbContext, userNames).ConfigureAwait(false);

            foreach (var session in connectionsBySession)
            {
                token.ThrowIfCancellationRequested();

                var refuse = AbsoluteSessionLifetime.IsExpired(dynamicEnvironment, session.Key.IssuedMilliseconds,
                    DateTimeOffset.UtcNow);

                if (!refuse && sessionStates.TryGetValue(session.Key.UserName, out var state))
                {
                    refuse = state.Blocked
                             || (state.ValidFromMilliseconds.HasValue
                                 && long.TryParse(session.Key.IssuedMilliseconds, NumberStyles.Integer,
                                     CultureInfo.InvariantCulture, out var issued)
                                 && issued < state.ValidFromMilliseconds.Value);
                }

                if (!refuse)
                {
                    continue;
                }

                foreach (var (registry, connection) in session)
                {
                    registry.Abort(connection.ConnectionId);
                    aborted++;
                }
            }

            return aborted;
        }
    }
}