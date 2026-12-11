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

using Jube.Cache.Resp.Models;

namespace Jube.Cache.Resp.Interfaces
{
    public interface ICacheInvokeIdempotencyRepository
    {
        Task<InvokeIdempotencyClaim> TryClaimAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            string requestHash, Guid entityAnalysisModelInstanceEntryGuid, DateTime referenceDate,
            TimeSpan inFlightLease, DateTime utcNow, string idempotencyKeyHash = null);

        Task CompleteAsync(int tenantRegistryId, Guid entityAnalysisModelGuid, string requestHash,
            Guid entityAnalysisModelInstanceEntryGuid, byte[] responseBody, string responseContentType,
            TimeSpan responseRetention, DateTime utcNow, string idempotencyKeyHash = null);

        Task FailAsync(int tenantRegistryId, Guid entityAnalysisModelGuid, string requestHash,
            Guid entityAnalysisModelInstanceEntryGuid, DateTime utcNow, string idempotencyKeyHash = null);

        Task ReleaseAsync(int tenantRegistryId, Guid entityAnalysisModelGuid, string requestHash,
            string idempotencyKeyHash = null);

        Task<InvokeIdempotencyResponse> GetResponseAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            Guid entityAnalysisModelInstanceEntryGuid);

        Task<long> DeleteByReferenceDateAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            DateTime thresholdReferenceDate, int limit, TimeSpan minimumRetention, DateTime utcNow,
            CancellationToken token = default);
    }
}
