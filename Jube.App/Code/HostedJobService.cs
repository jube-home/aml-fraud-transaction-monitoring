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
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code
{
    public abstract class HostedJobService(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log,
        string service,
        IBackgroundJobRegistry backgroundJobs) : BackgroundService
    {
        protected DynamicEnvironment.DynamicEnvironment JobEnvironment => dynamicEnvironment;

        protected ILog JobLog => log;

        protected async Task RunAsync(string name, string enable, string wait, long defaultWaitMilliseconds,
            Func<BackgroundJobRun, CancellationToken, Task> cycle, CancellationToken token, TimeSpan? delay = null,
            Func<CancellationToken, Task> beforeFirstCycle = null)
        {
            if (enable != null && !"True".Equals(dynamicEnvironment.AppSettings(enable),
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var milliseconds = HostedServiceSettings.Number(dynamicEnvironment, log, wait, defaultWaitMilliseconds);
            var job = backgroundJobs.Register($"{service}:{name}");

            job.Started();

            Exception ended = null;

            try
            {
                await Task.Delay(delay ?? TimeSpan.FromSeconds(30), token).ConfigureAwait(false);

                if (beforeFirstCycle != null)
                {
                    await beforeFirstCycle(token).ConfigureAwait(false);
                }

                while (!token.IsCancellationRequested)
                {
                    using (var run = job.Start())
                    {
                        try
                        {
                            await cycle(run, token).ConfigureAwait(false);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException ||
                                                   !token.IsCancellationRequested)
                        {
                            run.Failed(ex);
                            log.Error($"{service}: the {name} cycle failed.", ex);
                        }
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(milliseconds), token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException ex)
            {
                ended = ex;
                log.Info($"Graceful Cancellation {service}: {name}.");
            }
            catch (Exception ex)
            {
                ended = ex;
                log.Error($"{service}: the {name} loop ended and will not be restarted.", ex);
            }
            finally
            {
                job.Ended(ended, token.IsCancellationRequested);
            }
        }
    }
}
