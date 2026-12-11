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

using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using log4net;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process.Library;

namespace Jube.Service.Process
{
    public sealed class ProcessCatalogueJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IProcessDefinitionGuard guard,
        IBackgroundJobRegistry backgroundJobs)
    {
        private static readonly TimeSpan startDelay = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan interval = TimeSpan.FromMinutes(2);

        public Task StartAsync(CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("ProcessCatalogue:Reconcile"), startDelay,
                interval, ReconcileAsync, log, null, token);
        }

        private async Task ReconcileAsync(BackgroundJobRun run, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            if (LibraryInstall())
            {
                await new ProcessLibraryInstaller(dbContext, guard, log).InstallAsync(token).ConfigureAwait(false);
            }

            var result = await new ProcessCatalogueReconciler(dbContext, engine, tenantMapper, guard, log)
                .ReconcileOnceAsync(token).ConfigureAwait(false);

            run.Items(result.Checked);

            if (result.Failed > 0)
            {
                run.Failed(new InvalidOperationException(
                    $"{result.Failed} process definitions failed to reconcile."));
            }

            if (LibraryInstall())
            {
                await new ProcessDemonstrationSeeder(dbContext).SeedAsync(token).ConfigureAwait(false);
                await new ProcessDemonstrationStarter(dbContext, engine, tenantMapper, log)
                    .StartAsync(token).ConfigureAwait(false);
                await new ApprovalProcessDemonstrationStarter(dbContext, engine, tenantMapper, log)
                    .StartAsync(token).ConfigureAwait(false);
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

        private bool LibraryInstall()
        {
            return "True".Equals(dynamicEnvironment.AppSettings("ProcessLibraryInstall"),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
