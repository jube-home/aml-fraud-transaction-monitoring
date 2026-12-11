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

using System.Globalization;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using log4net;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Process.Models;
using Jube.Service.Process.Tools;
using Jube.Service.Reactivity.Interfaces;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Process
{
    public sealed class ProcessWorkerJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IExternalTaskSource source,
        IProcessTenantMapper tenantMapper,
        IEnumerable<IStepExecutor> executors,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs,
        ILlmPromptRunner? llmRunner = null,
        IAgentTurnRunner? agentRunner = null)
    {
        private static readonly TimeSpan failureDelay = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan idleDelay = TimeSpan.FromSeconds(5);

        public Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("ProcessWorker:Poll");

            return PollAsync(BuildWorker(), job, token);
        }

        private ProcessStepWorker BuildWorker()
        {
            var factory = () => DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var stepServices = new ServiceAgentServiceProvider(log, stringLocalizerFactory, serviceChangeBus, null,
                dynamicEnvironment);

            var notify = new NotifyStepExecutor(dynamicEnvironment, log);
            var decision = new DecisionStepExecutor(factory, stepServices, log);
            var approval = new ApprovalStepExecutor(factory, stepServices, log);

            IStepExecutor[] natives = llmRunner is null
                ? [notify, decision, approval]
                : [notify, decision, approval, new LlmStepExecutor(llmRunner)];

            var handlers = new List<IStepExecutor>(executors)
            {
                new ServiceOperationStepExecutor(factory, stepServices,
                    new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")), log),
                notify,
                decision,
                approval,
                new ToolStepExecutor(factory, stepServices,
                    new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")), log,
                    natives)
            };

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

            return new ProcessStepWorker(factory, source, tenantMapper, new ProcessIdentityResolver(factory, log),
                handlers, options, log, ProcessChangeAnnouncer.For(serviceChangeBus), backgroundJobs);
        }

        private Task PollAsync(ProcessStepWorker worker, BackgroundJob job, CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(job, TimeSpan.Zero, TimeSpan.Zero,
                (run, cancellationToken) => PollOnceAsync(worker, run, cancellationToken), log, null, token);
        }

        private async Task PollOnceAsync(ProcessStepWorker worker, BackgroundJobRun run, CancellationToken token)
        {
            try
            {
                var handled = await worker.RunOnceAsync(token).ConfigureAwait(false);

                run.Items(handled);

                if (handled == 0)
                {
                    run.Skipped();
                    run.Dispose();

                    await JobWakeSignal.WaitAsync(JobWakeNames.ProcessWorker, idleDelay, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                run.Failed(ex);
                run.Dispose();

                log.Warn($"ProcessWorker: a poll failed ({ex.GetType().Name}); trying again shortly.", ex);

                await Task.Delay(failureDelay, token).ConfigureAwait(false);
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
