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

namespace Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using Data.Repository;
    using Jube.Data.Query.GetEntityAnalysisModelApiUsersQuery;

    public static class SyncEntityAnalysisModelApiUsersExtensions
    {
        public static async Task<Context> SyncEntityAnalysisModelApiUsersAsync(this Context context,
            int tenantRegistryId)
        {
            try
            {
                foreach (var (key, value) in context.EntityAnalysisModels.ActiveEntityAnalysisModels.Where(w =>
                             w.Value.Instance.TenantRegistryId == tenantRegistryId))
                {
                    context.Services.CancellationToken.ThrowIfCancellationRequested();

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug(
                            $"Entity Start: Checking if model {key} is started for the purpose determining adding Api Permissions.");
                    }

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug(
                            $"Entity Start: Executing a fetch of the role permissions for models and entity model key of {key}.");
                    }

                    var query = new GetEntityAnalysisModelApiUsersQuery(context.Services.DbContext);
                    var records = (await query.ExecuteAsync(key, context.Services.CancellationToken)).ToList();

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug(
                            $"Entity Start: Has fetch users for {key}.");
                    }

                    var shadowUsers = records.Select(record => record.Username).ToList();

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug(
                            $"Entity Start: Has mapped {shadowUsers.Count} users for {key}.  Will swap the shadow to primary.");
                    }

                    var builder = context.Snapshots.Builder(key, value);
                    builder.Users = shadowUsers;
                    builder.ApiKeyUsers =
                        [.. records.Where(record => record.HoldsApiKey).Select(record => record.Username)];

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug(
                            $"Entity Start: Concluded for {shadowUsers.Count} users for {key}.");
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"SyncEntityAnalysisModelApiUsersAsync: has produced an error {ex}");

                await new EntityAnalysisModelSynchronisationErrorRepository(context.Services.DbContext)
                    .InsertAsync(
                        EntityAnalysisModelSynchronisationErrorRepository
                            .EntityAnalysisModelSynchronisationErrorStepEnum.ApiUsers, ex.ToString(),
                        context.Services.CancellationToken).ConfigureAwait(false);

                throw;
            }

            return context;
        }
    }
}