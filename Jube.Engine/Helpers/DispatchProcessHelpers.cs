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

namespace Jube.Engine.Helpers
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using BackgroundTasks.Context;
    using Data.Context;
    using Data.Helpers;
    using EntityAnalysisModelInvoke.Models;

    public static class DispatchProcessHelpers
    {
        public static async Task DispatchProcessAsync(Context context, ActivationProcess process,
            Action<Exception> onFailed = null, bool retried = false,
            CancellationToken token = default)
        {
            try
            {
                var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    context.Services.DynamicEnvironment.AppSettings("ConnectionString"), context.Services.Log);

                try
                {
                    await ProcessEventEmitter.EmitActivationRuleMatchedAsync(dbContext, process.TenantRegistryId,
                        process.EntityAnalysisModelId, process.EntityAnalysisModelGuid,
                        process.EntityAnalysisModelName, process.ActivationRuleId, process.ActivationRuleGuid,
                        process.ActivationRuleName, process.ProcessDefinitionKey,
                        process.EntityAnalysisModelInstanceEntryGuid, process.ResponseElevation, process.Forced,
                        process.ReferenceDate, retried, token).ConfigureAwait(false);
                }
                finally
                {
                    try
                    {
                        await dbContext.CloseAsync().ConfigureAwait(false);
                    }
                    finally
                    {
                        await dbContext.DisposeAsync().ConfigureAwait(false);
                    }
                }

                if (context.Services.Log.IsInfoEnabled)
                {
                    context.Services.Log.Info(
                        $"Process Dispatch: Queued process {process.ProcessDefinitionKey} for activation rule {process.ActivationRuleId} and entry {process.EntityAnalysisModelInstanceEntryGuid}.");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                onFailed?.Invoke(ex);

                if (context.Services.Log.IsErrorEnabled)
                {
                    context.Services.Log.Error($"DispatchProcessAsync: Unexpected error: {ex}");
                }
            }
        }
    }
}
