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
using Jube.DynamicEnvironment;
using log4net;

namespace Jube.Service.Query.ModelGovernance
{
    public sealed class ModelGovernanceReviewJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public Task StartAsync(CancellationToken token)
        {
            var wait = TimeSpan.FromMilliseconds(DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                "WaitModelGovernanceReview", 86400000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("ModelGovernanceReviewJobs:Review"),
                TimeSpan.FromMinutes(3), wait, async (run, cancellationToken) =>
                {
                    await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                        dynamicEnvironment.AppSettings("ConnectionString"), log);

                    var notified = await ModelGovernanceReviewJob
                        .RunOnceAsync(dbContext, DateTime.UtcNow, cancellationToken)
                        .ConfigureAwait(false);

                    run.Items(notified);

                    if (notified == 0)
                    {
                        run.Skipped();
                    }

                    if (log.IsInfoEnabled)
                    {
                        log.Info($"ModelGovernanceReviewJobs: {notified} notified.");
                    }
                }, log, null, token);
        }
    }
}