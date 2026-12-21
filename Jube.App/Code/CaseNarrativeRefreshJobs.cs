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

using Jube.BackgroundJobs.PlatformHold;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Service.Query.CaseNarrative;
using Jube.Service.Query.CaseNarrative.Interfaces;
using Jube.Service.Query.CaseNarrative.Models;
using Jube.AskJooby.Settings.Interfaces;
using log4net;

namespace Jube.App.Code
{
    public sealed class CaseNarrativeRefreshJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ICaseNarrativeAgent agent,
        CaseNarrativeRefreshQueue queue,
        ILog log,
        IBackgroundJobRegistry backgroundJobs,
        IAskJoobySettings settings = null)
    {
        public static string NarrativeUser(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            return (dynamicEnvironment.AppSettings("CaseNarrativeUsers") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();
        }

        public static IReadOnlyList<string> NarrativeUsers(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            return (dynamicEnvironment.AppSettings("CaseNarrativeUsers") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        public static async Task<CaseNarrativeRefreshOutcome> RefreshAsUsersAsync(
            IReadOnlyList<string> users, int caseId,
            Func<string, int, CancellationToken, Task<CaseNarrativeRefreshOutcome>> refresh, ILog log,
            CancellationToken token)
        {
            foreach (var user in users)
            {
                var outcome = await refresh(user, caseId, token).ConfigureAwait(false);

                if (outcome != CaseNarrativeRefreshOutcome.NotEligible)
                {
                    return outcome;
                }
            }

            if (log.IsWarnEnabled)
            {
                log.Warn(
                    $"CaseNarrativeRefreshJobs: case {caseId} is not eligible for any of the {users.Count} configured narrative user(s); the requested refresh did nothing.");
            }

            return CaseNarrativeRefreshOutcome.NotEligible;
        }

        public async Task StartAsync(CancellationToken token)
        {
            var job = new CaseNarrativeJob(
                new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")),
                dynamicEnvironment,
                agent, log, settings: settings);

            var observed = backgroundJobs.Register("CaseNarrativeRefreshJobs:Refresh");

            await foreach (var caseId in queue.ReadAllAsync(token).ConfigureAwait(false))
            {
                await PlatformHoldGate.WaitAsync("CaseNarrativeRefreshJobs:Refresh", token).ConfigureAwait(false);

                using var run = observed.Start();

                try
                {
                    var users = NarrativeUsers(dynamicEnvironment);

                    if (users.Count == 0)
                    {
                        run.Skipped();

                        continue;
                    }

                    var outcome = await RefreshAsUsersAsync(users, caseId, job.RefreshCaseAsync, log, token)
                        .ConfigureAwait(false);

                    run.Items(1);

                    if (log.IsInfoEnabled)
                    {
                        log.Info($"CaseNarrativeRefreshJobs: case {caseId} refresh outcome {outcome}.");
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
                {
                    run.Failed(ex);
                    log.Error($"CaseNarrativeRefreshJobs: refreshing case {caseId} failed.", ex);
                }
                finally
                {
                    queue.Complete(caseId);
                }
            }
        }
    }
}