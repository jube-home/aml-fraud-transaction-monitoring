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
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Test.Infrastructure;

namespace Jube.Test.App.Code
{
    internal sealed class ProbeJobs(IBackgroundJobRegistry registry)
        : HostedJobService(
            TestDynamicEnvironment.Create(new Dictionary<string, string> { ["WaitProbe"] = "3600000" }),
            TestLog.NoOp, "Probe", registry)
    {
        public Task StartAsync(Func<BackgroundJobRun, CancellationToken, Task> cycle, CancellationToken token,
            Func<CancellationToken, Task>? beforeFirstCycle)
        {
            return RunAsync("Cycle", null, "WaitProbe", 3600000, cycle, token, TimeSpan.Zero, beforeFirstCycle);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            return Task.CompletedTask;
        }
    }
}
