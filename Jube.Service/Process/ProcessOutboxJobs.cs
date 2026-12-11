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
using Jube.Data.Helpers;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Interfaces;

namespace Jube.Service.Process
{
    public sealed class ProcessOutboxJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs)
    {
        private const int BatchSize = 50;
        private static readonly TimeSpan idleDelay = TimeSpan.FromSeconds(5);

        public Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register(JobWakeNames.ProcessOutbox);

            ProcessEventEmitter.Written = () => JobWakeSignal.Signal(JobWakeNames.ProcessOutbox);

            return BackgroundJobLoop.RunAsync(job, TimeSpan.Zero, idleDelay, DrainAsync, log,
                cancellationToken => JobWakeSignal.WaitAsync(JobWakeNames.ProcessOutbox, idleDelay,
                    cancellationToken), token);
        }

        private async Task DrainAsync(BackgroundJobRun run, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var result = await new ProcessOutboxDrainer(dbContext, engine, tenantMapper, log,
                    ProcessChangeAnnouncer.For(serviceChangeBus),
                    ActivationRuleProcessLimits.FromSettings(dynamicEnvironment.AppSettings))
                .DrainOnceAsync(BatchSize, token).ConfigureAwait(false);

            run.Items(result.Claimed);

            if (result is { Done: 0, Retried: 0, Dead: 0 })
            {
                run.Skipped();
            }

            if (result.Retried > 0 || result.Dead > 0)
            {
                run.Failed(new InvalidOperationException(
                    $"{result.Retried} event(s) retried and {result.Dead} dead lettered in a pass of {result.Claimed}."));
            }

            if (result.Claimed >= BatchSize)
            {
                JobWakeSignal.Signal(JobWakeNames.ProcessOutbox);
            }
        }
    }
}
