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

using System.Buffers.Binary;
using System.Text;
using Jube.Cache.Observability;
using Jube.Cache.Resp.Interfaces;
using Jube.Cache.Resp.Models;
using Jube.Extensions;
using Jube.ResilientRespConnection.Interfaces;
using log4net;
using StackExchange.Redis;

namespace Jube.Cache.Resp
{
    public class CacheInvokeIdempotencyRepository(
        IHybridResilientRespDatabase resilientRespResilientRespDatabase,
        ILog log) : ICacheInvokeIdempotencyRepository
    {
        private const int ClaimAttempts = 2;

        public Task<InvokeIdempotencyClaim> TryClaimAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            string requestHash, Guid entityAnalysisModelInstanceEntryGuid, DateTime referenceDate,
            TimeSpan inFlightLease, DateTime utcNow, string idempotencyKeyHash = null)
        {
            return CacheDiagnostics.RecordAsync("CacheInvokeIdempotencyRepository.TryClaimAsync", async () =>
            {
                try
                {
                    var respKey = RecordKey(tenantRegistryId, entityAnalysisModelGuid);
                    var respKeyIndex = IndexKey(tenantRegistryId, entityAnalysisModelGuid);
                    var respKeyKeys = KeyKey(tenantRegistryId, entityAnalysisModelGuid);
                    var nowMilliseconds = utcNow.ToUnixTimeMilliSeconds();

                    if (idempotencyKeyHash != null
                        && await IsBoundToAnotherRequestAsync(respKeyKeys, idempotencyKeyHash, requestHash)
                            .ConfigureAwait(false))
                    {
                        return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.KeyMismatch, Guid.Empty);
                    }

                    for (var attempt = 0; attempt < ClaimAttempts; attempt++)
                    {
                        var claimed = await resilientRespResilientRespDatabase.KeyFieldSetAsync(respKey, requestHash,
                            new InvokeIdempotencyRecord(entityAnalysisModelInstanceEntryGuid,
                                InvokeIdempotencyState.InFlight, nowMilliseconds, idempotencyKeyHash).ToBytes(),
                            When.NotExists).ConfigureAwait(false);

                        if (claimed)
                        {
                            await IndexOrReleaseAsync(respKey, respKeyIndex, requestHash, referenceDate)
                                .ConfigureAwait(false);

                            if (idempotencyKeyHash == null
                                || await BindKeyAsync(respKeyKeys, idempotencyKeyHash, requestHash)
                                    .ConfigureAwait(false))
                            {
                                return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Claimed,
                                    entityAnalysisModelInstanceEntryGuid, idempotencyKeyHash);
                            }

                            await ReleaseAsync(tenantRegistryId, entityAnalysisModelGuid, requestHash)
                                .ConfigureAwait(false);

                            return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.KeyMismatch,
                                Guid.Empty);
                        }

                        var existing = await resilientRespResilientRespDatabase.KeyFieldGetAsync(respKey, requestHash)
                            .ConfigureAwait(false);

                        if (existing.IsNull)
                        {
                            continue;
                        }

                        if (InvokeIdempotencyRecord.TryParse((byte[])existing, out var record))
                        {
                            return await ResolveExistingAsync(tenantRegistryId, entityAnalysisModelGuid, respKey,
                                    respKeyIndex, requestHash, record, referenceDate, inFlightLease, nowMilliseconds)
                                .ConfigureAwait(false);
                        }

                        log.Error(
                            $"Cache RESP: Invoke idempotency record for {respKey} is malformed, the request is refused.");

                        return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Unavailable, Guid.Empty);
                    }

                    return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Unavailable, Guid.Empty);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");

                    return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Unavailable, Guid.Empty);
                }
            });
        }

        public Task CompleteAsync(int tenantRegistryId, Guid entityAnalysisModelGuid, string requestHash,
            Guid entityAnalysisModelInstanceEntryGuid, byte[] responseBody, string responseContentType,
            TimeSpan responseRetention, DateTime utcNow, string idempotencyKeyHash = null)
        {
            return CacheDiagnostics.RecordAsync("CacheInvokeIdempotencyRepository.CompleteAsync", async () =>
            {
                try
                {
                    if (responseRetention > TimeSpan.Zero && responseBody is { Length: > 0 })
                    {
                        await resilientRespResilientRespDatabase.StringSetAsync(
                                ResponseKey(tenantRegistryId, entityAnalysisModelGuid,
                                    entityAnalysisModelInstanceEntryGuid),
                                PackResponse(responseBody, responseContentType), responseRetention)
                            .ConfigureAwait(false);
                    }

                    await resilientRespResilientRespDatabase.KeyFieldSetAsync(
                            RecordKey(tenantRegistryId, entityAnalysisModelGuid), requestHash,
                            new InvokeIdempotencyRecord(entityAnalysisModelInstanceEntryGuid,
                                InvokeIdempotencyState.Completed, utcNow.ToUnixTimeMilliSeconds(),
                                idempotencyKeyHash).ToBytes())
                        .ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");
                }
            });
        }

        public Task FailAsync(int tenantRegistryId, Guid entityAnalysisModelGuid, string requestHash,
            Guid entityAnalysisModelInstanceEntryGuid, DateTime utcNow, string idempotencyKeyHash = null)
        {
            return CacheDiagnostics.RecordAsync("CacheInvokeIdempotencyRepository.FailAsync", async () =>
            {
                try
                {
                    await resilientRespResilientRespDatabase.KeyFieldSetAsync(
                            RecordKey(tenantRegistryId, entityAnalysisModelGuid), requestHash,
                            new InvokeIdempotencyRecord(entityAnalysisModelInstanceEntryGuid,
                                InvokeIdempotencyState.Failed, utcNow.ToUnixTimeMilliSeconds(),
                                idempotencyKeyHash).ToBytes())
                        .ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");
                }
            });
        }

        public Task ReleaseAsync(int tenantRegistryId, Guid entityAnalysisModelGuid, string requestHash,
            string idempotencyKeyHash = null)
        {
            return CacheDiagnostics.RecordAsync("CacheInvokeIdempotencyRepository.ReleaseAsync", async () =>
            {
                try
                {
                    await Task.WhenAll(
                            resilientRespResilientRespDatabase.KeyFieldDeleteAsync(
                                RecordKey(tenantRegistryId, entityAnalysisModelGuid), [requestHash]),
                            resilientRespResilientRespDatabase.SortedSetRemoveAsync(
                                IndexKey(tenantRegistryId, entityAnalysisModelGuid), requestHash),
                            idempotencyKeyHash == null
                                ? Task.CompletedTask
                                : resilientRespResilientRespDatabase.KeyFieldDeleteAsync(
                                    KeyKey(tenantRegistryId, entityAnalysisModelGuid), [idempotencyKeyHash]))
                        .ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");
                }
            });
        }

        public Task<InvokeIdempotencyResponse> GetResponseAsync(int tenantRegistryId,
            Guid entityAnalysisModelGuid, Guid entityAnalysisModelInstanceEntryGuid)
        {
            return CacheDiagnostics.RecordAsync("CacheInvokeIdempotencyRepository.GetResponseAsync", async () =>
            {
                try
                {
                    var packed = await resilientRespResilientRespDatabase.StringGetAsync(
                        ResponseKey(tenantRegistryId, entityAnalysisModelGuid,
                            entityAnalysisModelInstanceEntryGuid)).ConfigureAwait(false);

                    return packed.IsNull ? null : UnpackResponse((byte[])packed);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");

                    return null;
                }
            });
        }

        public Task<long> DeleteByReferenceDateAsync(int tenantRegistryId, Guid entityAnalysisModelGuid,
            DateTime thresholdReferenceDate, int limit, TimeSpan minimumRetention, DateTime utcNow,
            CancellationToken token = default)
        {
            return CacheDiagnostics.RecordAsync("CacheInvokeIdempotencyRepository.DeleteByReferenceDateAsync",
                async () =>
                {
                    var respKey = RecordKey(tenantRegistryId, entityAnalysisModelGuid);
                    var respKeyIndex = IndexKey(tenantRegistryId, entityAnalysisModelGuid);
                    var respKeyKeys = KeyKey(tenantRegistryId, entityAnalysisModelGuid);
                    var thresholdMilliseconds = thresholdReferenceDate.ToUnixTimeMilliSeconds();
                    var retainAfterMilliseconds = utcNow.Add(-minimumRetention).ToUnixTimeMilliSeconds();
                    var skip = 0L;
                    var deleted = 0L;

                    while (!token.IsCancellationRequested)
                    {
                        var expired = await resilientRespResilientRespDatabase.SortedSetRangeByScoreWithScoresAsync(
                            respKeyIndex, double.NegativeInfinity, thresholdMilliseconds, Exclude.Stop,
                            skip: skip, take: limit).ConfigureAwait(false);

                        if (expired.Length == 0)
                        {
                            break;
                        }

                        var requestHashes = expired.Select(entry => entry.Element).ToArray();

                        var records = await resilientRespResilientRespDatabase.KeyFieldGetAsync(respKey, requestHashes)
                            .ConfigureAwait(false);

                        var toDelete = new List<RedisValue>(requestHashes.Length);
                        var keysToDelete = new List<RedisValue>();

                        for (var i = 0; i < requestHashes.Length; i++)
                        {
                            var parsed = !records[i].IsNull
                                         && InvokeIdempotencyRecord.TryParse((byte[])records[i], out var record)
                                ? record
                                : (InvokeIdempotencyRecord?)null;

                            if (parsed?.ClaimedAtUnixTimeMilliseconds > retainAfterMilliseconds)
                            {
                                skip++;

                                continue;
                            }

                            toDelete.Add(requestHashes[i]);

                            if (parsed?.IdempotencyKeyHash != null)
                            {
                                keysToDelete.Add(parsed.Value.IdempotencyKeyHash);
                            }
                        }

                        if (toDelete.Count == 0)
                        {
                            continue;
                        }

                        var fields = toDelete.ToArray();

                        await resilientRespResilientRespDatabase.KeyFieldDeleteAsync(respKey, fields)
                            .ConfigureAwait(false);

                        await resilientRespResilientRespDatabase.SortedSetRemoveAsync(respKeyIndex, fields)
                            .ConfigureAwait(false);

                        if (keysToDelete.Count > 0)
                        {
                            await resilientRespResilientRespDatabase.KeyFieldDeleteAsync(respKeyKeys,
                                [.. keysToDelete]).ConfigureAwait(false);
                        }

                        deleted += fields.Length;
                    }

                    return deleted;
                });
        }

        private async Task<InvokeIdempotencyClaim> ResolveExistingAsync(int tenantRegistryId,
            Guid entityAnalysisModelGuid, string respKey, string respKeyIndex, string requestHash,
            InvokeIdempotencyRecord record, DateTime referenceDate, TimeSpan inFlightLease, long nowMilliseconds)
        {
            if (record.State == InvokeIdempotencyState.Completed)
            {
                return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Completed,
                    record.EntityAnalysisModelInstanceEntryGuid);
            }

            var leaseHeld = record.State == InvokeIdempotencyState.InFlight
                            && nowMilliseconds - record.ClaimedAtUnixTimeMilliseconds < inFlightLease.TotalMilliseconds;

            if (leaseHeld)
            {
                return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.InFlight,
                    record.EntityAnalysisModelInstanceEntryGuid);
            }

            var respKeyTakeover =
                $"InvokeIdempotencyTakeover:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{requestHash}:{record.ClaimedAtUnixTimeMilliseconds}";

            if (!await resilientRespResilientRespDatabase.StringSetIfAbsentAsync(respKeyTakeover, 1, inFlightLease)
                    .ConfigureAwait(false))
            {
                return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.InFlight,
                    record.EntityAnalysisModelInstanceEntryGuid);
            }

            await resilientRespResilientRespDatabase.KeyFieldSetAsync(respKey, requestHash,
                    (record with
                    {
                        State = InvokeIdempotencyState.InFlight,
                        ClaimedAtUnixTimeMilliseconds = NextGeneration(record, nowMilliseconds)
                    }).ToBytes())
                .ConfigureAwait(false);

            await resilientRespResilientRespDatabase.SortedSetAddAsync(respKeyIndex, requestHash,
                referenceDate.ToUnixTimeMilliSeconds()).ConfigureAwait(false);

            return new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.TakenOver,
                record.EntityAnalysisModelInstanceEntryGuid, record.IdempotencyKeyHash);
        }

        private async Task IndexOrReleaseAsync(string respKey, string respKeyIndex, string requestHash,
            DateTime referenceDate)
        {
            try
            {
                await resilientRespResilientRespDatabase.SortedSetAddAsync(respKeyIndex, requestHash,
                    referenceDate.ToUnixTimeMilliSeconds()).ConfigureAwait(false);
            }
            catch
            {
                try
                {
                    await resilientRespResilientRespDatabase.KeyFieldDeleteAsync(respKey, [requestHash])
                        .ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Could not release an unindexed invoke idempotency claim as {ex}.");
                }

                throw;
            }
        }

        private static long NextGeneration(InvokeIdempotencyRecord record, long nowMilliseconds)
        {
            return Math.Max(nowMilliseconds, record.ClaimedAtUnixTimeMilliseconds + 1);
        }

        private static string RecordKey(int tenantRegistryId, Guid entityAnalysisModelGuid)
        {
            return $"InvokeIdempotency:{tenantRegistryId}:{entityAnalysisModelGuid:N}";
        }

        private async Task<bool> IsBoundToAnotherRequestAsync(string respKeyKeys, string idempotencyKeyHash,
            string requestHash)
        {
            var bound = await resilientRespResilientRespDatabase.KeyFieldGetAsync(respKeyKeys, idempotencyKeyHash)
                .ConfigureAwait(false);

            return !bound.IsNull && (string)bound != requestHash;
        }

        private async Task<bool> BindKeyAsync(string respKeyKeys, string idempotencyKeyHash, string requestHash)
        {
            if (await resilientRespResilientRespDatabase.KeyFieldSetAsync(respKeyKeys, idempotencyKeyHash,
                    requestHash, When.NotExists).ConfigureAwait(false))
            {
                return true;
            }

            return !await IsBoundToAnotherRequestAsync(respKeyKeys, idempotencyKeyHash, requestHash)
                .ConfigureAwait(false);
        }

        private static string KeyKey(int tenantRegistryId, Guid entityAnalysisModelGuid)
        {
            return $"InvokeIdempotencyKey:{tenantRegistryId}:{entityAnalysisModelGuid:N}";
        }

        private static string IndexKey(int tenantRegistryId, Guid entityAnalysisModelGuid)
        {
            return $"InvokeIdempotencyReferenceDate:{tenantRegistryId}:{entityAnalysisModelGuid:N}";
        }

        private static string ResponseKey(int tenantRegistryId, Guid entityAnalysisModelGuid,
            Guid entityAnalysisModelInstanceEntryGuid)
        {
            return
                $"InvokeIdempotencyResponse:{tenantRegistryId}:{entityAnalysisModelGuid:N}:{entityAnalysisModelInstanceEntryGuid:N}";
        }

        private static byte[] PackResponse(byte[] body, string contentType)
        {
            var contentTypeBytes = Encoding.UTF8.GetBytes(contentType ?? string.Empty);
            var packed = new byte[2 + contentTypeBytes.Length + body.Length];

            BinaryPrimitives.WriteUInt16LittleEndian(packed.AsSpan(0, 2), (ushort)contentTypeBytes.Length);
            contentTypeBytes.CopyTo(packed.AsSpan(2));
            body.CopyTo(packed.AsSpan(2 + contentTypeBytes.Length));

            return packed;
        }

        private static InvokeIdempotencyResponse UnpackResponse(byte[] packed)
        {
            if (packed is not { Length: >= 2 })
            {
                return null;
            }

            var contentTypeLength = BinaryPrimitives.ReadUInt16LittleEndian(packed.AsSpan(0, 2));

            if (packed.Length < 2 + contentTypeLength)
            {
                return null;
            }

            return new InvokeIdempotencyResponse([.. packed.AsSpan(2 + contentTypeLength)],
                Encoding.UTF8.GetString(packed, 2, contentTypeLength));
        }
    }
}