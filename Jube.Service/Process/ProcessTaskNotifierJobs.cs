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
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Interfaces;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Process
{
    public sealed class ProcessTaskNotifierJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs)
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(30);
        private readonly ProcessUnconfirmedSweepCursor unconfirmedCursor = new();

        public Task StartAsync(CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("ProcessTaskNotifier:Sweep"), interval,
                interval, SweepAsync, log, null, token);
        }

        private async Task SweepAsync(BackgroundJobRun run, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var minutes = int.TryParse(dynamicEnvironment.AppSettings("ProcessTaskIdleReleaseMinutes"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : 0;

            var mail = new Case.SendMail(dynamicEnvironment, log);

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
                .SweepOnceAsync(token).ConfigureAwait(false);

            run.Items(sweep.Notified);

            if (sweep.Failed > 0)
            {
                run.Failed(new InvalidOperationException($"{sweep.Failed} task notifications failed."));
            }
        }
    }
}
