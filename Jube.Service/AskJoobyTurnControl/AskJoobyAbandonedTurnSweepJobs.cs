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

using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using log4net;

namespace Jube.Service.AskJoobyTurnControl
{
    public sealed class AskJoobyAbandonedTurnSweepJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(60);

        public Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("AskJoobyAbandonedTurnSweep:Sweep");

            return BackgroundJobLoop.RunAsync(job, interval, interval, async (run, cancellationToken) =>
            {
                try
                {
                    await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                        dynamicEnvironment.AppSettings("ConnectionString"), log);

                    var closed = await AskJoobyAbandonedTurnSweep.RunAsync(dbContext, cancellationToken)
                        .ConfigureAwait(false);

                    run.Items(closed);

                    switch (closed)
                    {
                        case 0:
                            run.Skipped();
                            break;
                        case > 0 when log.IsWarnEnabled:
                            log.Warn($"AskJooby: closed {closed} abandoned turn(s) whose server stopped heartbeating.");
                            break;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException ||
                                           !cancellationToken.IsCancellationRequested)
                {
                    run.Failed(ex);
                    log.Warn("AskJooby: the abandoned turn sweep failed and will retry.", ex);
                }
            }, log, null, token);
        }
    }
}
