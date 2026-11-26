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

using Jube.BackgroundJobs.Interfaces;

using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Service.Query.EntityRiskRating;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code
{
    public sealed class EntityRiskReviewJobs(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, IBackgroundJobRegistry backgroundJobs)
        : HostedJobService(dynamicEnvironment, log, "EntityRiskReviewJobs", backgroundJobs)
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!"True".Equals(JobEnvironment.AppSettings("EnableEntityRiskReview"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            return RunAsync("Review", null, "WaitEntityRiskReview", 86400000, async (run, token) =>
            {
                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    JobEnvironment.AppSettings("ConnectionString"), JobLog);

                var notified = await EntityRiskReviewJob.RunOnceAsync(dbContext, DateTime.UtcNow, token)
                    .ConfigureAwait(false);

                run.Items(notified);

                if (notified == 0)
                {
                    run.Skipped();
                }

                if (JobLog.IsInfoEnabled)
                {
                    JobLog.Info($"EntityRiskReviewJobs: {notified} notified.");
                }
            }, stoppingToken, TimeSpan.FromMinutes(3));
        }
    }
}
