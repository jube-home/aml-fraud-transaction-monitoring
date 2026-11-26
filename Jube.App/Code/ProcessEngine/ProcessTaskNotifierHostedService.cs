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

using System.Globalization;
using System.Threading.Tasks;
using System.Threading;
using System;
using Jube.Data.Context;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process.Models;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.BackgroundJobs;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using log4net;

namespace Jube.App.Code.ProcessEngine
{
    public sealed class ProcessTaskNotifierHostedService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs) : BackgroundService
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(30);
        private readonly ProcessUnconfirmedSweepCursor unconfirmedCursor = new();

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var job = backgroundJobs.Register("ProcessTaskNotifier:Sweep");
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

                        var minutes = int.TryParse(dynamicEnvironment.AppSettings("ProcessTaskIdleReleaseMinutes"),
                            NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                            ? parsed
                            : 0;

                        var mail = new Jube.Case.SendMail(dynamicEnvironment, log);

                        var email = new ProcessTaskEmailOptions(
                            string.Equals(dynamicEnvironment.AppSettings("ProcessTaskEmail"), "True",
                                StringComparison.OrdinalIgnoreCase),
                            dynamicEnvironment.AppSettings("ProcessTaskEmailBaseUrl"),
                            (to, subject, body) => mail.TrySend(to, subject, body, false).Ok,
                            dynamicEnvironment.AppSettings("ProcessTaskEmailLanguage") ?? "en");

                        var sweep = await new ProcessTaskNotifier(dbContext, engine, tenantMapper, log,
                                minutes > 0 ? TimeSpan.FromMinutes(minutes) : null,
                                new ProcessTaskCaseLockRelease(dynamicEnvironment, log, stringLocalizerFactory,
                                    serviceChangeBus).ReleaseAsync, email,
                                ProcessChangeAnnouncer.For(serviceChangeBus), unconfirmedCursor)
                            .SweepOnceAsync(stoppingToken).ConfigureAwait(false);

                        run.Items(sweep.Notified);

                        if (sweep.Failed > 0)
                        {
                            run.Failed(new InvalidOperationException($"{sweep.Failed} task notifications failed."));
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException ||
                                               !stoppingToken.IsCancellationRequested)
                    {
                        run.Failed(ex);
                        log.Error("ProcessTaskNotifier: a sweep failed.", ex);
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
