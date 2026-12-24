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

using Jube.Cache.Observability;
using Jube.Cache.Resp.Interfaces;
using Jube.ResilientRespConnection.Interfaces;
using log4net;

namespace Jube.Cache.Resp
{
    public class CacheActivationNotificationIdempotencyRepository(
        IHybridResilientRespDatabase resilientRespResilientRespDatabase,
        ILog log) : ICacheActivationIdempotencyRepository
    {
        public Task<bool> CheckAndClaimIdempotencyAsync(int tenantRegistryId,
            Guid entityAnalysisModelGuid,
            Guid entityAnalysisModelActivationRuleGuid, Guid entityAnalysisModelInstanceEntryGuid)
        {
            return CacheDiagnostics.RecordAsync(
                "CacheActivationNotificationIdempotencyRepository.CheckAndClaimIdempotencyAsync", async () =>
                {
                    try
                    {
                        var respKey =
                            $"ActivationNotificationIdempotency:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{entityAnalysisModelActivationRuleGuid:N}";

                        var respJournal = $"IdempotencyJournal:{tenantRegistryId}:{entityAnalysisModelGuid:N}";
                        var respSetKey = $"{entityAnalysisModelInstanceEntryGuid:N}";

                        if (!await resilientRespResilientRespDatabase.SetAddAsync(respKey, respSetKey)
                                .ConfigureAwait(false))
                        {
                            return false;
                        }

                        await resilientRespResilientRespDatabase.SetAddAsync(respJournal, respKey)
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        log.Error($"Cache RESP: Has created an exception as {ex}.");

                        return false;
                    }

                    return true;
                });
        }

        public Task ReleaseAsync(int tenantRegistryId,
            Guid entityAnalysisModelGuid,
            Guid entityAnalysisModelActivationRuleGuid, Guid entityAnalysisModelInstanceEntryGuid)
        {
            return CacheDiagnostics.RecordAsync(
                "CacheActivationNotificationIdempotencyRepository.ReleaseAsync", async () =>
                {
                    try
                    {
                        var respKey =
                            $"ActivationNotificationIdempotency:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{entityAnalysisModelActivationRuleGuid:N}";

                        await resilientRespResilientRespDatabase
                            .SetRemoveAsync(respKey, $"{entityAnalysisModelInstanceEntryGuid:N}")
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        log.Error($"Cache RESP: Has created an exception as {ex}.");
                    }

                    return true;
                });
        }
    }
}