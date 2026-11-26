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
using Jube.Service.Process.Library;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code.ProcessEngine
{
    public sealed class ProcessCatalogueHostedService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IProcessDefinitionGuard guard,
        IBackgroundJobRegistry backgroundJobs) : BackgroundService
    {
        private static readonly TimeSpan startDelay = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan interval = TimeSpan.FromMinutes(2);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var job = backgroundJobs.Register("ProcessCatalogue:Reconcile");
            job.Started();

            Exception ended = null;

            try
            {
                await Task.Delay(startDelay, stoppingToken).ConfigureAwait(false);

                using var timer = new PeriodicTimer(interval);

                do
                {
                    using var run = job.Start();

                    try
                    {
                        await ReconcileAsync(run, stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException ||
                                               !stoppingToken.IsCancellationRequested)
                    {
                        run.Failed(ex);
                        log.Error("ProcessCatalogue: a reconciliation pass failed.", ex);
                    }
                } while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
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

        private async Task ReconcileAsync(BackgroundJobRun run, CancellationToken stoppingToken)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            if ("True".Equals(dynamicEnvironment.AppSettings("ProcessLibraryInstall"),
                    StringComparison.OrdinalIgnoreCase))
            {
                await new ProcessLibraryInstaller(dbContext, guard, log).InstallAsync(stoppingToken)
                    .ConfigureAwait(false);
            }

            var result = await new ProcessCatalogueReconciler(dbContext, engine, tenantMapper, guard, log)
                .ReconcileOnceAsync(stoppingToken).ConfigureAwait(false);

            run.Items(result.Checked);

            if (result.Failed > 0)
            {
                run.Failed(new InvalidOperationException(
                    $"{result.Failed} process definitions failed to reconcile."));
            }

            if ("True".Equals(dynamicEnvironment.AppSettings("ProcessLibraryInstall"),
                    StringComparison.OrdinalIgnoreCase))
            {
                await new ProcessDemonstrationSeeder(dbContext).SeedAsync(stoppingToken)
                    .ConfigureAwait(false);
                await new ProcessDemonstrationStarter(dbContext, engine, tenantMapper, log)
                    .StartAsync(stoppingToken).ConfigureAwait(false);
                await new ApprovalProcessDemonstrationStarter(dbContext, engine, tenantMapper, log)
                    .StartAsync(stoppingToken).ConfigureAwait(false);
            }

            if (result.Redeployed > 0 || result.Suspended > 0 || result.Failed > 0)
            {
                if (log.IsInfoEnabled)
                {
                    log.Info($"ProcessCatalogue: checked {result.Checked}, redeployed {result.Redeployed}, " +
                             $"suspended {result.Suspended}, failed {result.Failed}.");
                }
            }
        }
    }
}
