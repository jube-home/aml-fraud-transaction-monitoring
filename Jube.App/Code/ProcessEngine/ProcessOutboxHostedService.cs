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
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code.ProcessEngine
{
    public sealed class ProcessOutboxHostedService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs) : BackgroundService
    {
        private const int BatchSize = 50;
        private static readonly TimeSpan idleDelay = TimeSpan.FromSeconds(5);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var job = backgroundJobs.Register("ProcessOutbox");
            Exception ended = null;

            job.Started();

            try
            {
                using var timer = new PeriodicTimer(idleDelay);

                while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                {
                    try
                    {
                        int claimed;

                        do
                        {
                            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                                dynamicEnvironment.AppSettings("ConnectionString"), log);

                            using var run = job.Start();

                            try
                            {
                                var result = await new ProcessOutboxDrainer(dbContext, engine, tenantMapper, log,
                                        ProcessChangeAnnouncer.For(serviceChangeBus),
                                        ActivationRuleProcessLimits.FromSettings(dynamicEnvironment.AppSettings))
                                    .DrainOnceAsync(BatchSize, stoppingToken).ConfigureAwait(false);

                                claimed = result.Claimed;

                                run.Items(result.Claimed);

                                if (result.Done == 0 && result.Retried == 0 && result.Dead == 0)
                                {
                                    run.Skipped();
                                }

                                if (result.Retried > 0 || result.Dead > 0)
                                {
                                    run.Failed(new InvalidOperationException(
                                        $"{result.Retried} event(s) retried and {result.Dead} dead lettered in a pass of {result.Claimed}."));
                                }
                            }
                            catch (Exception ex) when (ex is not OperationCanceledException ||
                                                       !stoppingToken.IsCancellationRequested)
                            {
                                run.Failed(ex);

                                throw;
                            }
                        } while (claimed >= BatchSize);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException ||
                                               !stoppingToken.IsCancellationRequested)
                    {
                        log.Error("ProcessOutbox: a drain pass failed.", ex);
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
