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

using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using System;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Repository.Models;
using Jube.Dictionary;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.AsyncInvocationCallbackToken;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ResponseTimePipelineCounters;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.StagePerformanceCounters;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.TaskPerformanceCounters;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Exceptions;
using Jube.Engine.Helpers.Models;
using Jube.Engine.EntityAnalysisModelManager.Helpers;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Observability;
using Jube.RespMessageQueue.Exceptions;
using Jube.TaskCancellation.TaskHelper;
using Jube.TaskCancellation.TaskHelper.Models;

namespace Jube.Engine.EntityAnalysisModelInvoke
{
    using EntityAnalysisModel = EntityAnalysisModel;

    public static class EntityAnalysisModelInvoke
    {
        private const string InvokeGateName = "Invoke";

        public static async Task<Context.Context> InvokeAsync(EntityAnalysisModel entityAnalysisModel,
            MemoryStream inputStream, int? maxBytes = null,
            bool async = false, string idempotencyKey = null)
        {
            if (maxBytes.HasValue)
            {
                CheckLengthGuardsForExceptions(inputStream, maxBytes.Value);
            }

            var requestHash = entityAnalysisModel.InvokeIdempotencyEnabled() && !string.IsNullOrEmpty(idempotencyKey)
                ? HashHelper.GetHash(BytesOf(inputStream))
                : null;

            inputStream = await RaiseRequestEventAsync(entityAnalysisModel, inputStream, maxBytes)
                .ConfigureAwait(false);

            var extractor = new EntityAnalysisModelJsonExtractor(entityAnalysisModel,
                entityAnalysisModel.Dependencies.ActiveEntityAnalysisModels,
                entityAnalysisModel.Services.JubeEnvironment, entityAnalysisModel.Services.Log);

            var context = RecordParse(extractor.CreateContext(inputStream));
            var token = entityAnalysisModel.Services.CancellationToken;

            if (requestHash != null)
            {
                context.IdempotencyKeyHash = HashHelper.GetHash(idempotencyKey);
            }

            if (PlatformHoldGate.IsHeld() && UsesImplicit(async, context))
            {
                return await InvokeHeldImplicitAsyncAsync(context, requestHash, async,
                        RecreateContextFactory(extractor, inputStream), token)
                    .ConfigureAwait(false);
            }

            await PlatformHoldGate.WaitAsync(InvokeGateName, token).ConfigureAwait(false);

            context.Admit();

            try
            {
                if (requestHash != null)
                {
                    context = await context.ClaimIdempotencyAsync(requestHash, async,
                            RecreateContextFactory(extractor, inputStream))
                        .ConfigureAwait(false);
                }

                await CheckAsyncAndInvokeContextAsync(async, context, inputStream).ConfigureAwait(false);
            }
            catch
            {
                try
                {
                    await context.ReleaseActivationClaimsAsync().ConfigureAwait(false);
                    await context.ReleaseIdempotencyAsync().ConfigureAwait(false);
                }
                finally
                {
                    context.ReleaseAdmission();
                }

                throw;
            }

            return context;
        }

        private static Func<Guid, Context.Context> RecreateContextFactory(EntityAnalysisModelJsonExtractor extractor,
            MemoryStream inputStream)
        {
            return entityAnalysisModelInstanceEntryGuid =>
                RecordParse(extractor.CreateContext(inputStream, entityAnalysisModelInstanceEntryGuid));
        }

        private static bool UsesImplicit(bool async, Context.Context context)
        {
            return !async && context.EntityAnalysisModel.Flags.EnableImplicitAsync;
        }

        private static async Task<Context.Context> InvokeHeldImplicitAsyncAsync(Context.Context context,
            string requestHash, bool async, Func<Guid, Context.Context> recreateContext, CancellationToken token)
        {
            context.TraceLog($"will start implicit asynchronous invocation while the platform is held.");

            Task<Context.Context> gated = null;

            await InvokeWithImplicitAsyncTimeoutAsync(context,
                    () => gated = GateClaimAndInvokeAsync(context, requestHash, async, recreateContext, token))
                .ConfigureAwait(false);

            if (context.ImplicitAsyncTimedOut)
            {
                return context;
            }

            var completed = await gated.ConfigureAwait(false);
            completed.TraceLog($"has finished model invocation.");

            return completed;
        }

        private static async Task<Context.Context> GateClaimAndInvokeAsync(Context.Context context,
            string requestHash, bool async, Func<Guid, Context.Context> recreateContext, CancellationToken token)
        {
            await PlatformHoldGate.WaitAsync(InvokeGateName, token).ConfigureAwait(false);

            context.Admit();

            try
            {
                if (requestHash != null)
                {
                    context = await context.ClaimIdempotencyAsync(requestHash, async, recreateContext)
                        .ConfigureAwait(false);
                }

                await InvokeAsync(context).ConfigureAwait(false);
            }
            catch
            {
                try
                {
                    await context.ReleaseActivationClaimsAsync().ConfigureAwait(false);
                    await context.ReleaseIdempotencyAsync().ConfigureAwait(false);
                }
                finally
                {
                    context.ReleaseAdmission();
                }

                throw;
            }

            return context;
        }

        public static Context.Context RebuildContext(EntityAnalysisModel entityAnalysisModel,
            AsyncInvokeMessage message)
        {
            var extractor = new EntityAnalysisModelJsonExtractor(entityAnalysisModel,
                entityAnalysisModel.Dependencies.ActiveEntityAnalysisModels,
                entityAnalysisModel.Services.JubeEnvironment, entityAnalysisModel.Services.Log);

            var context = extractor.CreateContext(
                new MemoryStream(message.Request, 0, message.Request.Length, false, true),
                message.EntityAnalysisModelInstanceEntryGuid, message.ReferenceDate);

            context.EntityAnalysisModelInstanceEntryPayload.CreatedDate = message.CreatedDate;
            context.Async = true;
            context.FromAsyncInvokeQueue = true;
            context.RequestHash = message.RequestHash;
            context.IdempotencyKeyHash = message.IdempotencyKeyHash;
            context.IdempotencyClaimed = message.IdempotencyClaimed;

            return RecordParse(context, message.IsSampled);
        }

        private static Context.Context RecordParse(Context.Context context, bool? sampled = null)
        {
            if (sampled is { } received)
            {
                context.LogSampled = received;
                context.EntityAnalysisModelInstanceEntryPayload.IsSampled = received;
            }
            else
            {
                DetermineSampled(context);
            }

            if (context.LogSampled)
            {
                var parseStages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages ??=
                    new InvokeStagePerformance();

                parseStages.Parse = new StageDuration
                {
                    DurationMicroseconds =
                        (long)(context.Stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency))
                };
            }

            context.RecordResponseTime("Parse");

            return context;
        }

        private static ReadOnlySpan<byte> BytesOf(MemoryStream inputStream)
        {
            return inputStream.TryGetBuffer(out var buffer) ? buffer.AsSpan() : inputStream.ToArray();
        }

        public static Task InvokeAsync(EntityAnalysisModel entityAnalysisModel,
            DictionaryNoBoxing<string> dictionaryNoBoxing, int entityAnalysisModelReprocessingRuleInstanceId,
            ReprocessingArchiveBatch reprocessingArchiveBatch = null, ReplayArchivedTransaction archived = null)
        {
            var extractor = new EntityAnalysisModelDictionaryNoBoxingExtractor(entityAnalysisModel,
                entityAnalysisModel.Dependencies.ActiveEntityAnalysisModels,
                entityAnalysisModel.Services.JubeEnvironment, entityAnalysisModel.Services.Log);

            var context = extractor.CreateContext(dictionaryNoBoxing, entityAnalysisModelReprocessingRuleInstanceId,
                archived);
            context.EntityAnalysisModelInstanceEntryPayload.ReprocessingArchiveBatch = reprocessingArchiveBatch;
            DetermineSampled(context);

            if (context.LogSampled)
            {
                var parseStages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages ??=
                    new InvokeStagePerformance();

                parseStages.Parse = new StageDuration
                {
                    DurationMicroseconds =
                        (long)(context.Stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency))
                };
            }

            context.RecordResponseTime("Parse");

            return InvokeAsync(context);
        }

        public static async Task InvokeAsync(Context.Context context)
        {
            if (!context.Admitted)
            {
                await PlatformHoldGate.WaitWithinRunAsync(InvokeGateName,
                        context.EntityAnalysisModel.Services.CancellationToken)
                    .ConfigureAwait(false);

                context.Admit();
            }

            try
            {
                await InvokePipelineAsync(context).ConfigureAwait(false);
            }
            finally
            {
                context.ReleaseAdmission();
            }
        }

        private static async Task InvokePipelineAsync(Context.Context context)
        {
            try
            {
                context.TraceLog(
                    $"has started the invocation timer and will now update the reference date and check that it is not older than the latest stored, else exception.");

                IncrementModelInvokeCounter(context);

                await context.StageAfterAsync(InvokeStage.Parse).ConfigureAwait(false);
                await context.RaiseIdempotencyStageAsync().ConfigureAwait(false);
                await context.StageBeforeAsync(InvokeStage.CheckIntegrityAndUpsert, false).ConfigureAwait(false);

                await context.CheckIntegrityAndUpsertAsync(context.EntityAnalysisModel.Services.CacheService)
                    .ConfigureAwait(false);

                await context.StageAfterAsync(InvokeStage.CheckIntegrityAndUpsert).ConfigureAwait(false);
                context.RecordResponseTime("CheckIntegrityAndUpsert");

                context.TraceLog(
                    $"has configured startup options. The model invocation counter is {context.EntityAnalysisModel.Counters.ModelInvokeCounter} and " +
                    $"reprocessing is set to {context.Effects.IsReplay}. Will now proceed" +
                    $" to create the Invoke Context and execute Inline Functions. " +
                    $"Has updated reference date to {context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate}.");

                if (context.Snapshot.Svirfd.Any)
                {
                    if (!await context.StageBeforeAsync(InvokeStage.Svirfd).ConfigureAwait(false))
                    {
                        await context.ExecuteSvirfdAsync().ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.Svirfd).ConfigureAwait(false);
                    context.RecordResponseTime("Svirfd");
                }

                if (!await context.StageBeforeAsync(InvokeStage.InlineFunctions).ConfigureAwait(false))
                {
                    await context.ExecuteInlineFunctionsAsync().ConfigureAwait(false);
                }

                await context.StageAfterAsync(InvokeStage.InlineFunctions).ConfigureAwait(false);
                context.RecordResponseTime("InlineFunctions");

                if (!await context.StageBeforeAsync(InvokeStage.InlineScripts).ConfigureAwait(false))
                {
                    await context.ExecuteInlineScriptsAsync();
                }

                await context.StageAfterAsync(InvokeStage.InlineScripts).ConfigureAwait(false);
                context.RecordResponseTime("InlineScripts");

                if (!await context.StageBeforeAsync(InvokeStage.Gateway).ConfigureAwait(false))
                {
                    await context.ExecuteGatewayRulesAsync().ConfigureAwait(false);
                }

                await context.StageAfterAsync(InvokeStage.Gateway).ConfigureAwait(false);
                context.RecordResponseTime("Gateway");

                if (context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule)
                {
                    if (!await context.StageBeforeAsync(InvokeStage.CacheDbStorage).ConfigureAwait(false))
                    {
                        context.ExecuteCacheDbStorage(context.EntityAnalysisModel.Services.CacheService,
                            context.Snapshot.DistinctSearchKeys);
                    }

                    await context.StageAfterAsync(InvokeStage.CacheDbStorage).ConfigureAwait(false);
                    context.RecordResponseTime("CacheDbStorage");

                    var ranSanctions = !await context.StageBeforeAsync(InvokeStage.Sanctions).ConfigureAwait(false);
                    var ranTtlCounters = !await context.StageBeforeAsync(InvokeStage.TtlCounters).ConfigureAwait(false);

                    var ranGraph = context.Snapshot.GraphRecall.Any &&
                                   !await context.StageBeforeAsync(InvokeStage.Graph).ConfigureAwait(false);

                    var ranAbstractionRulesWithSearchKeys = !await context
                        .StageBeforeAsync(InvokeStage.AbstractionRulesWithSearchKeys).ConfigureAwait(false);

                    if (ranSanctions)
                    {
                        context.PendingReadTasks.Add(TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(
                            TaskType.SanctionsAsync,
                            async () => await context.ExecuteSanctionsAsync().ConfigureAwait(false),
                            context.Log, true));
                    }

                    if (ranTtlCounters)
                    {
                        context.PendingReadTasks.Add(TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(
                            TaskType.TtlCountersAsync,
                            async () => await context.ExecuteTtlCountersAsync().ConfigureAwait(false),
                            context.Log));
                    }

                    if (ranGraph)
                    {
                        context.PendingReadTasks.Add(TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(
                            TaskType.GraphAsync,
                            async () => await context.ExecuteGraphRecallAsync().ConfigureAwait(false),
                            context.Log));
                    }

                    if (ranAbstractionRulesWithSearchKeys)
                    {
                        context.PendingReadTasks.Add(TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(
                            TaskType.AbstractionRulesWithSearchKeysAsync,
                            async () => await context.ExecuteAbstractionRulesWithSearchKeysAsync()
                                .ConfigureAwait(false),
                            context.Log));
                    }

                    await context.StageBeforeAsync(InvokeStage.JoinReadTasks, false).ConfigureAwait(false);
                    await context.WaitReadTasksAsync().ConfigureAwait(false);
                    await context.StageAfterAsync(InvokeStage.Sanctions).ConfigureAwait(false);
                    await context.StageAfterAsync(InvokeStage.TtlCounters).ConfigureAwait(false);

                    if (context.Snapshot.GraphRecall.Any)
                    {
                        await context.StageAfterAsync(InvokeStage.Graph).ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.AbstractionRulesWithSearchKeys).ConfigureAwait(false);
                    await context.StageAfterAsync(InvokeStage.JoinReadTasks).ConfigureAwait(false);
                    context.RecordResponseTime("JoinReadTasks");

                    if (!await context.StageBeforeAsync(InvokeStage.AbstractionRulesWithoutSearchKeys)
                            .ConfigureAwait(false))
                    {
                        await context.ExecuteAbstractionRulesWithoutSearchKeysAsync().ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.AbstractionRulesWithoutSearchKeys)
                        .ConfigureAwait(false);

                    context.RecordResponseTime("AbstractionRulesWithoutSearchKeys");

                    if (!await context.StageBeforeAsync(InvokeStage.AbstractionCalculations).ConfigureAwait(false))
                    {
                        await context.ExecuteAbstractionCalculationsAsync().ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.AbstractionCalculations).ConfigureAwait(false);
                    context.RecordResponseTime("AbstractionCalculations");

                    if (!await context.StageBeforeAsync(InvokeStage.ExhaustiveAdaptation).ConfigureAwait(false))
                    {
                        await context.ExecuteExhaustiveAdaptationAsync().ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.ExhaustiveAdaptation).ConfigureAwait(false);
                    context.RecordResponseTime("ExhaustiveAdaptation");

                    if (!await context.StageBeforeAsync(InvokeStage.AdvancedAnalyticsAdaptation)
                            .ConfigureAwait(false))
                    {
                        await context.ExecuteAdvancedAnalyticsAdaptationAsync().ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.AdvancedAnalyticsAdaptation).ConfigureAwait(false);
                    context.RecordResponseTime("AdvancedAnalyticsAdaptation");

                    if (!await context.StageBeforeAsync(InvokeStage.HttpAdaptation).ConfigureAwait(false))
                    {
                        await context.ExecuteHttpAdaptationsAsync().ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.HttpAdaptation).ConfigureAwait(false);
                    context.RecordResponseTime("HttpAdaptation");

                    context.ComputeThresholdBreaches();

                    if (!await context.StageBeforeAsync(InvokeStage.Activation).ConfigureAwait(false))
                    {
                        await context.ExecuteActivationsAsync().ConfigureAwait(false);
                    }
                    else if (context.Effects.IsReplay)
                    {
                        await context.ExecuteActivationsAsync(true).ConfigureAwait(false);
                    }

                    await context.StageAfterAsync(InvokeStage.Activation).ConfigureAwait(false);
                    context.RecordResponseTime("Activation");
                }

                await context.StageBeforeAsync(InvokeStage.JoinWriteTasks, false).ConfigureAwait(false);
                await context.WaitWriteTasksAsync().ConfigureAwait(false);
                await context.StageAfterAsync(InvokeStage.JoinWriteTasks).ConfigureAwait(false);
                context.RecordResponseTime("JoinWriteTasks");

                await context.StageBeforeAsync(InvokeStage.WriteResponse, false).ConfigureAwait(false);
                await context.WriteResponseJsonAndQueueAsynchronousResponseMessageAsync().ConfigureAwait(false);
                await context.StageAfterAsync(InvokeStage.WriteResponse).ConfigureAwait(false);
                context.RecordResponseTime("WriteResponse");
                await context.CompleteIdempotencyAsync().ConfigureAwait(false);

                await context.StageBeforeAsync(InvokeStage.BuildArchivePayload, false).ConfigureAwait(false);
                await context.ActivationRuleBuildArchivePayloadAsync().ConfigureAwait(false);
                await context.StageAfterAsync(InvokeStage.BuildArchivePayload).ConfigureAwait(false);
                context.RecordResponseTime("BuildArchivePayload");

                var totalDurationMicroseconds =
                    (long)(context.Stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency));

                context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.TotalDurationMicroseconds =
                    totalDurationMicroseconds;

                if (context.Effects.Allows(ReplayEffect.ModelCounters))
                {
                    Interlocked.Add(ref context.EntityAnalysisModel.Counters.ModelTotalResponseTime,
                        (int)(context.Stopwatch.ElapsedTicks * 1000000 / Stopwatch.Frequency));

                    InterlockedMinMax.AccumulateMin(ref context.EntityAnalysisModel.Counters.MinModelResponseTime,
                        totalDurationMicroseconds);

                    InterlockedMinMax.AccumulateMax(ref context.EntityAnalysisModel.Counters.MaxModelResponseTime,
                        totalDurationMicroseconds);
                }

                if (context.Effects.Allows(ReplayEffect.PerformanceAccumulators))
                {
                    RecordStagePerformance(context);
                    RecordResponseTimePipelinePerformance(context);
                    RecordTaskPerformance(context);
                }

                context.TraceLog($"all model invocation processing has completed.");
            }
            catch (ReferenceDateInFutureException)
            {
                await context.ReleaseActivationClaimsAsync().ConfigureAwait(false);
                await context.ReleaseIdempotencyAsync().ConfigureAwait(false);

                throw;
            }
            catch (OperationCanceledException)
            {
                await context.ReleaseActivationClaimsAsync().ConfigureAwait(false);
                await context.FailIdempotencyAsync().ConfigureAwait(false);

                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException
                                       && ex is not ReferenceDateInFutureException
                                       && ex is not ExceededQueueLengthException
                                       && ex is not ZeroBytesException
                                       && ex is not ExceededBytesException)
            {
                context.Log.Error(
                    $"Entity Invoke: {context.EntityAnalysisModel.Instance.Id} has created a general error as {ex}.");

                await context.ReleaseActivationClaimsAsync().ConfigureAwait(false);
                await context.FailIdempotencyAsync().ConfigureAwait(false);

                await context.RaiseAfterAsync(InlineScriptEventKind.Error, null, null, ex.GetType().Name, ex)
                    .ConfigureAwait(false);

                if (context.Effects.IsReplay || ex is RespMessageQueueException)
                {
                    throw;
                }

                if (context.FromAsyncInvokeQueue)
                {
                    throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.ProcessingFailed,
                        $"The asynchronous invocation failed before it was archived ({ex.GetType().Name}).", ex);
                }
            }
        }

        private const int DefaultImplicitAsyncTimeoutMilliseconds = 5000;

        private static async ValueTask<MemoryStream> RaiseRequestEventAsync(EntityAnalysisModel entityAnalysisModel,
            MemoryStream inputStream, int? maxBytes)
        {
            if (entityAnalysisModel.Snapshot?.EntityAnalysisModelInlineScripts is not { Count: > 0 })
            {
                return inputStream;
            }

            var requestContext = new Context.Context
            {
                EntityAnalysisModel = entityAnalysisModel,
                Log = entityAnalysisModel.Services?.Log,
                Environment = entityAnalysisModel.Services?.JubeEnvironment
            };

            if (!requestContext.HasEvent(InlineScriptEventKind.Request, EventPhase.Before))
            {
                return inputStream;
            }

            var outcome = await requestContext.RaiseBeforeAsync(InlineScriptEventKind.Request, null, null,
                entityAnalysisModel.Instance?.Name, inputStream.ToArray()).ConfigureAwait(false);

            var body = outcome.Value ?? [];
            var replaced = new MemoryStream(body, 0, body.Length, false, true);

            if (maxBytes.HasValue)
            {
                CheckLengthGuardsForExceptions(replaced, maxBytes.Value);
            }

            return replaced;
        }

        private static async Task CheckAsyncAndInvokeContextAsync(bool async, Context.Context context,
            MemoryStream inputStream)
        {
            if (async)
            {
                context.TraceLog($"will start asynchronous invocation.");

                await EnqueueForAsyncInvocationOfContextAsync(context, inputStream).ConfigureAwait(false);
                context.ReleaseAdmission();
            }
            else if (context.EntityAnalysisModel.Flags.EnableImplicitAsync)
            {
                context.TraceLog($"will start implicit asynchronous invocation.");
                await InvokeWithImplicitAsyncTimeoutAsync(context).ConfigureAwait(false);
            }
            else
            {
                context.TraceLog($"will start synchronous invocation.");
                await InvokeAsync(context).ConfigureAwait(false);
            }

            context.TraceLog($"has finished model invocation.");
        }

        private static Task InvokeWithImplicitAsyncTimeoutAsync(Context.Context context)
        {
            return InvokeWithImplicitAsyncTimeoutAsync(context, () => InvokeAsync(context));
        }

        private static async Task InvokeWithImplicitAsyncTimeoutAsync(Context.Context context,
            Func<Task> startInvocation)
        {
            Interlocked.Increment(ref context.EntityAnalysisModel.Counters.ModelImplicitAsyncInvokeCounter);

            var timeoutMilliseconds = context.EntityAnalysisModel.Flags.ImplicitAsyncTimeoutMilliseconds ??
                                      DefaultImplicitAsyncTimeoutMilliseconds;

            var stableSnapshot = new EntityAnalysisModelInstanceEntryPayload
            {
                EntityAnalysisModelInstanceEntryGuid = context.EntityAnalysisModelInstanceEntryPayload
                    .EntityAnalysisModelInstanceEntryGuid,
                EntityInstanceEntryId = context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId,
                CreatedDate = context.EntityAnalysisModelInstanceEntryPayload.CreatedDate,
                ReferenceDate = context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate,
                EntityAnalysisModelGuid = context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelGuid,
                EntityAnalysisModelName = context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelName,
                EntityAnalysisModelInstanceGuid =
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceGuid,
                EntityAnalysisModelInstanceName =
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceName,
                EntityAnalysisModelReprocessingRuleInstanceId = context.EntityAnalysisModelInstanceEntryPayload
                    .EntityAnalysisModelReprocessingRuleInstanceId
            };

            var invocation = startInvocation();

            try
            {
                await invocation.WaitAsync(TimeSpan.FromMilliseconds(timeoutMilliseconds)).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                Interlocked.Increment(ref context.EntityAnalysisModel.Counters.ModelImplicitAsyncTimeoutCounter);
                context.Async = true;
                context.ImplicitAsyncTimedOut = true;
                stableSnapshot.ImplicitAsyncTimedOut = true;
                context.EntityAnalysisModelInstanceEntryPayload.ImplicitAsyncTimedOut = true;

                var timeoutResponseJson = BuildJsonResponses.BuildFullJson(
                    stableSnapshot, context.EntityAnalysisModel.JsonSerializationHelper.ArchiveJsonSerializer);

                context.ImplicitAsyncTimeoutResponseJson = timeoutResponseJson;
                context.ImplicitAsyncTimeoutResponseBody = ResponseFinaliser.ToWire(context, timeoutResponseJson);
                context.EntityAnalysisModelInstanceEntryPayload.ResponseJson = timeoutResponseJson;

                context.EntityAnalysisModel.Services.ImplicitAsyncInvocationTracker.TrackOverdueInvocation(
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid,
                    context.EntityAnalysisModel, invocation);
            }
        }

        private static void CheckLengthGuardsForExceptions(MemoryStream inputStream, int maxBytes)
        {
            if (inputStream.Length == 0)
            {
                throw new ZeroBytesException();
            }

            if (inputStream.Length > maxBytes)
            {
                throw new ExceededBytesException();
            }
        }

        private static async Task EnqueueForAsyncInvocationOfContextAsync(Context.Context context,
            MemoryStream inputStream)
        {
            var queue = context.EntityAnalysisModel.ConcurrentQueues.PendingEntityInvoke;
            var owner = context.QueueOwner();

            if (await queue.CountAsync(owner, CancellationToken.None).ConfigureAwait(false) >=
                int.Parse(context.EntityAnalysisModel.Services.JubeEnvironment.AppSettings(
                    "MaximumModelInvokeAsyncQueue")))
            {
                throw new ExceededQueueLengthException();
            }

            context.Async = true;

            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            await queue.EnqueueAsync(owner, new AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = payload.EntityAnalysisModelInstanceEntryGuid,
                TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = context.EntityAnalysisModel.Instance.Guid,
                Request = inputStream.ToArray(),
                ReferenceDate = payload.ReferenceDate,
                CreatedDate = payload.CreatedDate,
                IsSampled = context.LogSampled,
                RequestHash = context.RequestHash,
                IdempotencyKeyHash = context.IdempotencyKeyHash,
                IdempotencyClaimed = context.IdempotencyClaimed
            }, CancellationToken.None).ConfigureAwait(false);

            var asyncInvocationCallbackToken = new AsyncInvocationCallbackToken
            {
                EntityAnalysisModelInstanceEntryGuid = context.EntityAnalysisModelInstanceEntryPayload
                    .EntityAnalysisModelInstanceEntryGuid
            };

            context.EntityAnalysisModelInstanceEntryPayload.ResponseJson = BuildJsonResponses.BuildFullJson(
                asyncInvocationCallbackToken,
                context.EntityAnalysisModel.JsonSerializationHelper.ArchiveJsonSerializer);

            // ReSharper disable once MethodHasAsyncOverload
#pragma warning disable VSTHRD103
            ResponseFinaliser.Apply(context);
#pragma warning restore VSTHRD103
        }

        private static void IncrementModelInvokeCounter(Context.Context context)
        {
            if (!context.Effects.Allows(ReplayEffect.ModelCounters))
            {
                return;
            }

            Interlocked.Increment(ref context.EntityAnalysisModel.Counters.ModelInvokeCounter);
        }

        private static void DetermineSampled(Context.Context context)
        {
            var flags = context.EntityAnalysisModel.Flags;

            context.LogSampled = !flags.EnableLogsInfo
                                 || !flags.EnableSampling
                                 || context.Random.NextDouble() * 100.0 < flags.SamplePercentage.GetValueOrDefault();

            context.EntityAnalysisModelInstanceEntryPayload.IsSampled = context.LogSampled;
        }

        private static void RecordStagePerformance(Context.Context context)
        {
            if (!context.LogSampled)
            {
                return;
            }

            var stages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages;

            if (stages == null)
            {
                return;
            }

            foreach (var (name, stage) in stages.EnumerateStages())
            {
                EngineDiagnostics.StageDuration.Record(stage.DurationMicroseconds / 1000.0,
                    new KeyValuePair<string, object>("stage", name),
                    new KeyValuePair<string, object>("model", context.EntityAnalysisModel.Instance.Name));

                var accumulator =
                    context.EntityAnalysisModel.StagePerformanceCounters.Stages.GetOrAdd(name,
                        _ => new StagePerformanceAccumulator());

                Interlocked.Add(ref accumulator.TotalMicroseconds, stage.DurationMicroseconds);
                InterlockedMinMax.AccumulateMin(ref accumulator.MinMicroseconds, stage.DurationMicroseconds);
                InterlockedMinMax.AccumulateMax(ref accumulator.MaxMicroseconds, stage.DurationMicroseconds);
                Interlocked.Increment(ref accumulator.InvokeCount);
            }
        }

        private static void RecordResponseTimePipelinePerformance(Context.Context context)
        {
            var pipeline = context.EntityAnalysisModelInstanceEntryPayload.ResponseTimePipeline;

            if (pipeline == null)
            {
                return;
            }

            foreach (var entry in pipeline.Entries)
            {
                EngineDiagnostics.ResponseTimePipelineDuration.Record(entry.DurationMicroseconds / 1000.0,
                    new KeyValuePair<string, object>("stage", entry.Stage));

                var accumulator =
                    context.EntityAnalysisModel.ResponseTimePipelineCounters.Stages.GetOrAdd(entry.Stage,
                        _ => new ResponseTimePipelineAccumulator());

                Interlocked.Add(ref accumulator.TotalMicroseconds, entry.DurationMicroseconds);
                InterlockedMinMax.AccumulateMin(ref accumulator.MinMicroseconds, entry.DurationMicroseconds);
                InterlockedMinMax.AccumulateMax(ref accumulator.MaxMicroseconds, entry.DurationMicroseconds);
                Interlocked.Add(ref accumulator.TotalAllocatedBytes, entry.AllocatedBytes);
                InterlockedMinMax.AccumulateMin(ref accumulator.MinAllocatedBytes, entry.AllocatedBytes);
                InterlockedMinMax.AccumulateMax(ref accumulator.MaxAllocatedBytes, entry.AllocatedBytes);
                Interlocked.Increment(ref accumulator.InvokeCount);
            }
        }

        private static void RecordTaskPerformance(Context.Context context)
        {
            if (!context.LogSampled)
            {
                return;
            }

            var taskWrapperStats =
                context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.TaskWrapperStats;

            if (taskWrapperStats == null)
            {
                return;
            }

            foreach (var (direction, name, task) in taskWrapperStats.EnumerateTasks())
            {
                EngineDiagnostics.TaskDuration.Record(task.ComputeTimeMicroseconds / 1000.0,
                    new KeyValuePair<string, object>("direction", direction),
                    new KeyValuePair<string, object>("task", name));

                var key = $"{direction}.{name}";

                var accumulator =
                    context.EntityAnalysisModel.TaskPerformanceCounters.Tasks.GetOrAdd(key,
                        _ => new TaskPerformanceAccumulator());

                Interlocked.Add(ref accumulator.TotalMicroseconds, task.ComputeTimeMicroseconds);
                InterlockedMinMax.AccumulateMin(ref accumulator.MinMicroseconds, task.ComputeTimeMicroseconds);
                InterlockedMinMax.AccumulateMax(ref accumulator.MaxMicroseconds, task.ComputeTimeMicroseconds);
                Interlocked.Add(ref accumulator.TotalAllocatedBytes, task.Memory);
                InterlockedMinMax.AccumulateMin(ref accumulator.MinAllocatedBytes, task.Memory);
                InterlockedMinMax.AccumulateMax(ref accumulator.MaxAllocatedBytes, task.Memory);
                Interlocked.Increment(ref accumulator.InvokeCount);
            }
        }
    }
}