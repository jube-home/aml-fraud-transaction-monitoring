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
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Process;
using Jube.Service.Process.Tools;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;

namespace Jube.App.Code.ProcessEngine
{
    public sealed class ProcessWorkerHostedService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IExternalTaskSource source,
        IProcessTenantMapper tenantMapper,
        IEnumerable<IStepExecutor> executors,
        IServiceProvider applicationServices,
        IBackgroundJobRegistry backgroundJobs) : BackgroundService
    {
        private static readonly TimeSpan failureDelay = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan idleDelay = TimeSpan.FromSeconds(5);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!"True".Equals(dynamicEnvironment.AppSettings("ProcessWorkerEnabled"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var job = backgroundJobs.Register("ProcessWorker:Poll");
            job.Started();

            Exception ended = null;

            try
            {
                var worker = BuildWorker();

                await PollAsync(worker, job, stoppingToken).ConfigureAwait(false);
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

        private ProcessStepWorker BuildWorker()
        {
            Func<DbContext> factory = () => DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var stepServices = new ServiceAgentServiceProvider(log,
                applicationServices.GetRequiredService<IStringLocalizerFactory>(),
                applicationServices.GetRequiredService<IServiceChangeBus>(), null, dynamicEnvironment);

            var notify = new NotifyStepExecutor(dynamicEnvironment, log);
            var decision = new DecisionStepExecutor(factory, stepServices, log);
            var approval = new ApprovalStepExecutor(factory, stepServices, log);

            var handlers = new List<IStepExecutor>(executors)
            {
                new ServiceOperationStepExecutor(factory, stepServices,
                    dynamicEnvironment.AppSettings("ConnectionString"), log),
                notify,
                decision,
                approval,
                new ToolStepExecutor(factory, stepServices, dynamicEnvironment.AppSettings("ConnectionString"), log,
                    [notify, decision, approval])
            };

            var agentRunner = applicationServices.GetService<IAgentTurnRunner>();

            if (agentRunner is not null)
            {
                handlers.Add(new AgentStepExecutor(agentRunner));
            }

            var options = new ProcessWorkerOptions
            {
                BatchSize = Integer("ProcessWorkerBatchSize", 10),
                LockDuration = TimeSpan.FromSeconds(Integer("ProcessWorkerLockSeconds", 120)),
                MaxConcurrency = Integer("ProcessWorkerMaxConcurrency", 8),
                MaxConcurrencyPerTenant = Integer("ProcessWorkerMaxConcurrencyPerTenant", 4)
            };

            var worker = new ProcessStepWorker(factory, source, tenantMapper,
                new ProcessIdentityResolver(factory, log), handlers, options, log,
                ProcessChangeAnnouncer.For(applicationServices.GetRequiredService<IServiceChangeBus>()),
                backgroundJobs);

            return worker;
        }

        private async Task PollAsync(ProcessStepWorker worker, BackgroundJob job, CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using var run = job.Start();

                try
                {
                    var handled = await worker.RunOnceAsync(stoppingToken).ConfigureAwait(false);

                    run.Items(handled);

                    if (handled == 0)
                    {
                        run.Skipped();
                        run.Dispose();

                        await Task.Delay(idleDelay, stoppingToken).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    run.Failed(ex);
                    run.Dispose();

                    log.Warn($"ProcessWorker: a poll failed ({ex.GetType().Name}); trying again shortly.", ex);

                    await Task.Delay(failureDelay, stoppingToken).ConfigureAwait(false);
                }
            }
        }

        private int Integer(string name, int fallback)
        {
            return int.TryParse(dynamicEnvironment.AppSettings(name), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var value) && value > 0
                ? value
                : fallback;
        }
    }
}
