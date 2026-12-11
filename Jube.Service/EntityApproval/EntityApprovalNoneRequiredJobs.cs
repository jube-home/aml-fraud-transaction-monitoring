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
using Jube.Data.Query;
using Jube.Data.Query.ApproveWhereNoneRequiredQuery;
using Jube.Data.Query.GetModelApprovalRequirementsQuery;
using Jube.Data.Repository;
using log4net;

namespace Jube.Service.EntityApproval
{
    public sealed class EntityApprovalNoneRequiredJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(5);

        public Task StartAsync(CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("EntityApprovalNoneRequired:Sweep"), interval,
                interval, SweepAsync, log, null, token);
        }

        private async Task SweepAsync(BackgroundJobRun run, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var approved = await SweepOnceAsync(dbContext,
                ApprovalRequirements.FromSettings(dynamicEnvironment.AppSettings), token).ConfigureAwait(false);

            run.Items(approved);

            if (approved == 0)
            {
                run.Skipped();
            }
        }

        public static async Task<int> SweepOnceAsync(DbContext dbContext, ApprovalRequirements defaults,
            CancellationToken token = default)
        {
            var models = await new EntityAnalysisModelRepository(dbContext).GetAllTenantsAsync(token)
                .ConfigureAwait(false);

            var approved = 0;

            foreach (var model in models)
            {
                if (!model.TenantRegistryId.HasValue
                    || (!defaults.AnyWithoutApproval() && string.IsNullOrEmpty(model.ApprovalRequirements)))
                {
                    continue;
                }

                var requirements = await new GetModelApprovalRequirementsQuery(dbContext,
                        model.TenantRegistryId.Value)
                    .ExecuteAsync(model.Id, defaults, token).ConfigureAwait(false);

                if (!requirements.AnyWithoutApproval())
                {
                    continue;
                }

                approved += await new ApproveWhereNoneRequiredQuery(dbContext)
                    .ExecuteAsync(model.Id, requirements, token).ConfigureAwait(false);
            }

            return approved;
        }
    }
}
