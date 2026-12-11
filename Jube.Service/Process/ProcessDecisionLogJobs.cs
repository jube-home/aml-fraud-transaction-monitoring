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
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Process.Abstractions.Interfaces;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessDecisionLogJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IBackgroundJobRegistry backgroundJobs)
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(5);

        public Task StartAsync(CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("ProcessDecisionLog:Collect"), interval,
                interval, CollectAsync, log, null, token);
        }

        private async Task CollectAsync(BackgroundJobRun run, CancellationToken token)
        {
            int handled;

            do
            {
                await PlatformHoldGate.WaitWithinRunAsync("ProcessDecisionLog:Collect", token).ConfigureAwait(false);

                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                handled = await new ProcessDecisionCollector(dbContext, engine, tenantMapper, log)
                    .SweepOnceAsync(token).ConfigureAwait(false);
                run.Items(handled);
            } while (handled >= ProcessDecisionCollector.BatchSize);

            if (run.ItemCount == 0)
            {
                run.Skipped();
            }
        }
    }
}
