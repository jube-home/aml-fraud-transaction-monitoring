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

using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Options;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Case;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;

namespace Jube.App.Code.ProcessEngine
{
    public sealed class ProcessTaskNotifierHostedService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceChangeBus serviceChangeBus) : BackgroundService
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(30);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(interval);

            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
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

                    await new ProcessTaskNotifier(dbContext, engine, tenantMapper, log,
                            minutes > 0 ? TimeSpan.FromMinutes(minutes) : null, ReleaseCaseLockAsync, email,
                            ProcessChangeAnnouncer.For(serviceChangeBus))
                        .SweepOnceAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    log.Error("ProcessTaskNotifier: a sweep failed.", ex);
                }
            }
        }

        private async Task ReleaseCaseLockAsync(string user, int caseId)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var pending = (short)CaseDecisionState.Pending;

            if (await dbContext.CaseDecisionRequest.AnyAsync(w => w.CaseId == caseId && w.StateId == pending)
                    .ConfigureAwait(false))
            {
                return;
            }

            var cases = await CaseService.CreateAsync(dbContext, user, log, stringLocalizerFactory, serviceChangeBus,
                dynamicEnvironment, new Engine.Helpers.JsonSerializationHelper()).ConfigureAwait(false);

            var found = await cases.GetByIdAsync(caseId).ConfigureAwait(false);

            if (found is null || !found.Locked || !string.Equals(found.LockedUser, user, StringComparison.Ordinal))
            {
                return;
            }

            found.Locked = false;
            found.LockedUser = null;

            await cases.UpdateAsync(found).ConfigureAwait(false);
        }
    }
}
