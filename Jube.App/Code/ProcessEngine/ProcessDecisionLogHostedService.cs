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

using System;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code.ProcessEngine
{
    public sealed class ProcessDecisionLogHostedService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper) : BackgroundService
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(5);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(interval);

            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                try
                {
                    int handled;

                    do
                    {
                        await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                            dynamicEnvironment.AppSettings("ConnectionString"), log);

                        handled = await new ProcessDecisionCollector(dbContext, engine, tenantMapper, log)
                            .SweepOnceAsync(stoppingToken).ConfigureAwait(false);
                    } while (handled >= ProcessDecisionCollector.BatchSize);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    log.Error("ProcessDecisionLog: a collection pass failed.", ex);
                }
            }
        }
    }
}
