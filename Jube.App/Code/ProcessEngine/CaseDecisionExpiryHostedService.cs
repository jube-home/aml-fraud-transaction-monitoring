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

using Jube.BackgroundJobs.Interfaces;

using System;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code.ProcessEngine
{
    public sealed class CaseDecisionExpiryHostedService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs) : BackgroundService
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(60);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var job = backgroundJobs.Register("CaseDecisionExpiry:Sweep");
            job.Started();

            Exception ended = null;

            try
            {
                using var timer = new PeriodicTimer(interval);

                while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                {
                    using var run = job.Start();

                    try
                    {
                        await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                            dynamicEnvironment.AppSettings("ConnectionString"), log);

                        var expired = await new CaseDecisionExpirySweeper(dbContext, engine, log,
                            ProcessChangeAnnouncer.For(serviceChangeBus)).SweepOnceAsync(stoppingToken)
                            .ConfigureAwait(false);

                        run.Items(expired);

                        if (expired == 0)
                        {
                            run.Skipped();
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException ||
                                               !stoppingToken.IsCancellationRequested)
                    {
                        run.Failed(ex);
                        log.Error("CaseDecisionExpirySweeper: a sweep failed.", ex);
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
