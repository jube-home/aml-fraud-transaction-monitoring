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

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Jube.Cache.Resp.Models;
using Jube.Data.Repository.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.AsyncInvocationCallbackToken;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Observability;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions
{
    public static class IdempotencyExtensions
    {
        private const int DefaultInFlightLeaseSeconds = 60;
        private const int DefaultResponseRetentionSeconds = 300;

        public static bool InvokeIdempotencyEnabled(this EntityAnalysisModel entityAnalysisModel)
        {
            return entityAnalysisModel.Services?.CacheService != null
                   && string.Equals(entityAnalysisModel.Services.JubeEnvironment?.AppSettings("InvokeIdempotency"),
                       "True", StringComparison.OrdinalIgnoreCase);
        }

        extension(Context context)
        {
            public async Task<Context> ClaimIdempotencyAsync(string requestHash,
                bool async, Func<Guid, Context> recreateContext)
            {
                var current = context;
                var stopwatch = Stopwatch.StartNew();
                var model = current.EntityAnalysisModel;
                var payload = current.EntityAnalysisModelInstanceEntryPayload;

                var claim = await model.Services.CacheService.CacheInvokeIdempotencyRepository.TryClaimAsync(
                    model.Instance.TenantRegistryId, model.Instance.Guid, requestHash,
                    payload.EntityAnalysisModelInstanceEntryGuid, payload.ReferenceDate,
                    TimeSpan.FromSeconds(Setting(context, "InvokeIdempotencyInFlightLeaseSeconds",
                        DefaultInFlightLeaseSeconds)),
                    current.TimeProvider.GetUtcNow().UtcDateTime, current.IdempotencyKeyHash).ConfigureAwait(false);

                RecordOutcome(claim.Outcome);

                switch (claim.Outcome)
                {
                    case InvokeIdempotencyOutcome.Claimed:
                        current.TraceLog($"has claimed invoke idempotency for request hash {requestHash}.");

                        break;
                    case InvokeIdempotencyOutcome.TakenOver:
                        Interlocked.Increment(ref model.Counters.ModelInvokeIdempotencyTakeoverCounter);

                        current.TraceLog(
                            $"has taken over a failed or abandoned invocation for request hash {requestHash} and will continue as {claim.EntityAnalysisModelInstanceEntryGuid}.");

                        var recreated = recreateContext(claim.EntityAnalysisModelInstanceEntryGuid);
                        recreated.AdoptAdmission(current);
                        current = recreated;

                        break;
                    case InvokeIdempotencyOutcome.Unavailable:
                        Interlocked.Increment(ref model.Counters.ModelInvokeIdempotencyUnavailableCounter);

                        current.TraceLog(
                            $"could not claim invoke idempotency for request hash {requestHash} as the cache did not answer, so the request is refused.");

                        throw new InvokeIdempotencyUnavailableException();
                    case InvokeIdempotencyOutcome.KeyMismatch:
                        current.TraceLog(
                            $"carries an Idempotency-Key that is already bound to a different request body than hash {requestHash}, so the request is refused.");

                        throw new IdempotencyKeyMismatchException();
                    case InvokeIdempotencyOutcome.InFlight:
                    case InvokeIdempotencyOutcome.Completed:
                    default:
                        Interlocked.Increment(ref model.Counters.ModelInvokeDuplicateCounter);

                        current.TraceLog(
                            $"is a duplicate of {claim.EntityAnalysisModelInstanceEntryGuid} for request hash {requestHash} with outcome {claim.Outcome}, so it is not processed.");

                        throw await BuildDuplicateAsync(current, claim, async).ConfigureAwait(false);
                }

                current.RequestHash = requestHash;
                current.IdempotencyKeyHash = claim.IdempotencyKeyHash;
                current.IdempotencyClaimed = true;

                stopwatch.Stop();

                if (current.LogSampled)
                {
                    var stages = current.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages ??=
                        new InvokeStagePerformance();

                    stages.Idempotency = new StageDuration
                    {
                        DurationMicroseconds = (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency))
                    };
                }

                current.RecordResponseTime("Idempotency");

                return current;
            }

            public async ValueTask RaiseIdempotencyStageAsync()
            {
                if (!context.IdempotencyClaimed)
                {
                    return;
                }

                await context.StageBeforeAsync(InvokeStage.Idempotency, false).ConfigureAwait(false);
                await context.StageAfterAsync(InvokeStage.Idempotency).ConfigureAwait(false);
            }

            public async Task CompleteIdempotencyAsync()
            {
                if (!context.IdempotencyClaimed)
                {
                    return;
                }

                context.IdempotencyClaimed = false;

                var model = context.EntityAnalysisModel;
                var (body, contentType) = ResponseFinaliser.ResolveCompleted(context);

                await model.Services.CacheService.CacheInvokeIdempotencyRepository.CompleteAsync(
                    model.Instance.TenantRegistryId, model.Instance.Guid, context.RequestHash,
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid,
                    body, contentType,
                    TimeSpan.FromSeconds(Setting(context, "InvokeIdempotencyResponseRetentionSeconds",
                        DefaultResponseRetentionSeconds)),
                    context.TimeProvider.GetUtcNow().UtcDateTime, context.IdempotencyKeyHash).ConfigureAwait(false);

                context.TraceLog($"has completed invoke idempotency for request hash {context.RequestHash}.");
            }

            public async Task FailIdempotencyAsync()
            {
                if (!context.IdempotencyClaimed)
                {
                    return;
                }

                context.IdempotencyClaimed = false;

                var model = context.EntityAnalysisModel;

                await model.Services.CacheService.CacheInvokeIdempotencyRepository.FailAsync(
                    model.Instance.TenantRegistryId, model.Instance.Guid, context.RequestHash,
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid,
                    context.TimeProvider.GetUtcNow().UtcDateTime, context.IdempotencyKeyHash).ConfigureAwait(false);

                context.TraceLog(
                    $"has marked invoke idempotency as failed for request hash {context.RequestHash}, so a retry may take over.");
            }

            public async Task ReleaseIdempotencyAsync()
            {
                if (!context.IdempotencyClaimed)
                {
                    return;
                }

                context.IdempotencyClaimed = false;

                var model = context.EntityAnalysisModel;

                await model.Services.CacheService.CacheInvokeIdempotencyRepository.ReleaseAsync(
                    model.Instance.TenantRegistryId, model.Instance.Guid, context.RequestHash,
                    context.IdempotencyKeyHash).ConfigureAwait(false);

                context.TraceLog(
                    $"has released invoke idempotency for request hash {context.RequestHash} as the request was rejected before processing.");
            }
        }

        private static async Task<DuplicateInvocationException> BuildDuplicateAsync(Context context,
            InvokeIdempotencyClaim claim, bool async)
        {
            var model = context.EntityAnalysisModel;
            var inProgress = claim.Outcome == InvokeIdempotencyOutcome.InFlight;

            if (async)
            {
                var token = BuildJsonResponses.BuildFullJson(
                    new AsyncInvocationCallbackToken
                    {
                        EntityAnalysisModelInstanceEntryGuid = claim.EntityAnalysisModelInstanceEntryGuid
                    }, model.JsonSerializationHelper.ArchiveJsonSerializer);

                return new DuplicateInvocationException(claim.EntityAnalysisModelInstanceEntryGuid, inProgress,
                    ResponseFinaliser.ToWire(context, token), ResponseFinaliser.DefaultContentType(context));
            }

            if (inProgress)
            {
                return new DuplicateInvocationException(claim.EntityAnalysisModelInstanceEntryGuid, true);
            }

            var response = await model.Services.CacheService.CacheInvokeIdempotencyRepository.GetResponseAsync(
                    model.Instance.TenantRegistryId, model.Instance.Guid, claim.EntityAnalysisModelInstanceEntryGuid)
                .ConfigureAwait(false);

            return new DuplicateInvocationException(claim.EntityAnalysisModelInstanceEntryGuid, false,
                response?.Body, response?.ContentType);
        }

        private static int Setting(Context context, string key, int fallback)
        {
            return int.TryParse(context.EntityAnalysisModel.Services.JubeEnvironment.AppSettings(key),
                out var parsed) && parsed >= 0
                ? parsed
                : fallback;
        }

        private static void RecordOutcome(InvokeIdempotencyOutcome outcome)
        {
            EngineDiagnostics.InvokeIdempotencyCount.Add(1,
                new KeyValuePair<string, object>("outcome", outcome.ToString()));
        }
    }
}