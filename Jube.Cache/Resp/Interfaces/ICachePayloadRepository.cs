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

namespace Jube.Cache.Resp.Interfaces
{
    using Dictionary;
    using StackExchange.Redis;

    public interface ICachePayloadRepository
    {
        Task InsertAsync(int tenantRegistryId,
            Guid entityAnalysisModelGuid, DictionaryNoBoxing<int> payload,
            DateTime referenceDate, Guid entityAnalysisModelInstanceEntryGuid);

        Task UpsertAsync(int tenantRegistryId,
            Guid entityAnalysisModelGuid, DictionaryNoBoxing<int> payload,
            DateTime referenceDate, Guid entityAnalysisModelInstanceEntryGuid);

        Task DeleteByReferenceDatePreferReplicaAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            DateTime referenceDate, int limit, CancellationToken token = default);

        Task<List<RedisValue>> GetSortedSetKeysAsync(
            int tenantRegistryId,
            Guid entityAnalysisModelGuid,
            string key,
            string value,
            int limit,
            Guid excludeGuid);

        Task<bool> JournalHoldsEntryAsync(
            int tenantRegistryId,
            Guid entityAnalysisModelGuid,
            string key,
            string value,
            DateTime referenceDate,
            Guid entityAnalysisModelInstanceEntryGuid);

        Task<Dictionary<string, DictionaryNoBoxing<int>>> GetPayloadBatchAsync(
            int tenantRegistryId,
            Guid entityAnalysisModelGuid,
            IReadOnlyCollection<RedisValue> keys,
            Guid entityAnalysisModelInstanceEntryGuid);
    }
}
