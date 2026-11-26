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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Service.Repository.AskJoobySetting;
using Jube.Service.AskJoobyTurnControl;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code.AskJooby
{
    public sealed class AskJoobyAbandonedTurnSweepService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs) : BackgroundService
    {
        public static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!"True".Equals(AskJoobyStartupSettings.Read(dynamicEnvironment, "EnableAskJooby"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var job = backgroundJobs.Register("AskJoobyAbandonedTurnSweep:Sweep");
            job.Started();

            Exception ended = null;

            try
            {
                using var timer = new PeriodicTimer(Interval);

                while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                {
                    using var run = job.Start();

                    try
                    {
                        await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                            dynamicEnvironment.AppSettings("ConnectionString"), log);

                        var closed = await AskJoobyAbandonedTurnSweep.RunAsync(dbContext, stoppingToken)
                            .ConfigureAwait(false);

                        run.Items(closed);

                        if (closed == 0)
                        {
                            run.Skipped();
                        }

                        if (closed > 0 && log.IsWarnEnabled)
                        {
                            log.Warn($"AskJooby: closed {closed} abandoned turn(s) whose server stopped heartbeating.");
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException ||
                                               !stoppingToken.IsCancellationRequested)
                    {
                        run.Failed(ex);
                        log.Warn("AskJooby: the abandoned turn sweep failed and will retry.", ex);
                    }
                }
            }
            catch (Exception ex)
            {
                ended = ex;

                throw;
            }
            finally
            {
                job.Ended(ended, stoppingToken.IsCancellationRequested);
            }
        }
    }
}
