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

using System.Net;
using System.Net.Http.Headers;
using Jube.Rag.Embedding.Interfaces;
using Jube.Rag.Embedding.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Polly;
using Polly.Retry;

namespace Jube.Rag.Embedding
{
    public sealed class RagEmbeddingClient : IRagEmbeddingClient, IDisposable
    {
        private static readonly Dictionary<RagEmbeddingWarningCode, string> messages = new()
        {
            [RagEmbeddingWarningCode.NotConfigured] =
                "The embedding engine is not configured: the endpoint, key and model settings are all required, so no request was made.",
            [RagEmbeddingWarningCode.Unauthorized] =
                "The embedding engine rejected the credentials, so no further requests were made.",
            [RagEmbeddingWarningCode.RateLimited] =
                "The embedding engine is rate limiting requests and retries were exhausted.",
            [RagEmbeddingWarningCode.ServerError] =
                "The embedding engine answered with a server error that persisted after retries and splitting the batch.",
            [RagEmbeddingWarningCode.Unreachable] =
                "The embedding engine could not be reached, so no further requests were made.",
            [RagEmbeddingWarningCode.Timeout] =
                "The embedding engine did not answer within the request timeout.",
            [RagEmbeddingWarningCode.ClientError] =
                "The embedding engine refused the request as invalid.",
            [RagEmbeddingWarningCode.ResponseMalformed] =
                "The embedding engine answered with a body that is not a valid embeddings response.",
            [RagEmbeddingWarningCode.ResponseCountMismatch] =
                "The embedding engine answered with a different number of vectors than texts sent.",
            [RagEmbeddingWarningCode.ResponseIndexInvalid] =
                "The embedding engine answered with an index that is duplicated or out of range, so the vectors could not be matched to their texts.",
            [RagEmbeddingWarningCode.WrongDimension] =
                "The embedding engine answered with a vector of the wrong width, which was discarded.",
            [RagEmbeddingWarningCode.NonFiniteValue] =
                "The embedding engine answered with a vector holding a value that is not a finite number, which was discarded.",
            [RagEmbeddingWarningCode.EmptyInput] =
                "The text is empty and cannot be embedded.",
            [RagEmbeddingWarningCode.EngineFailing] =
                "The embedding engine failed too many requests in a row, so no further requests were made.",
            [RagEmbeddingWarningCode.Cancelled] =
                "Embedding was cancelled before every text was embedded."
        };

        private readonly HttpClient http;

        private readonly ILogger logger;

        private readonly ResiliencePipeline<RagEmbeddingAttempt> pipeline;

        private readonly RagEmbeddingOptions options;

        private readonly bool ownsHttp;

        private readonly TimeProvider timeProvider;

        public RagEmbeddingClient(
            HttpClient http,
            RagEmbeddingOptions options,
            ILogger? logger = null,
            TimeProvider? timeProvider = null,
            Func<TimeSpan, CancellationToken, Task>? delay = null)
        {
            ArgumentNullException.ThrowIfNull(http);
            ArgumentNullException.ThrowIfNull(options);

            this.http = http;
            this.options = options;
            this.logger = logger ?? NullLogger.Instance;
            this.timeProvider = timeProvider ?? TimeProvider.System;
            pipeline = BuildPipeline(delay is null
                ? this.timeProvider
                : new RagEmbeddingDelayTimeProvider(this.timeProvider, delay));
        }

        private RagEmbeddingClient(RagEmbeddingOptions options, ILogger? logger)
            : this(CreateHttpClient(), options, logger)
        {
            ownsHttp = true;
        }

        public async Task<RagEmbeddingResult> EmbedAsync(IReadOnlyList<RagEmbeddingInput> inputs,
            Func<IReadOnlyList<RagEmbeddingItem>, CancellationToken, Task>? onBatch = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(inputs);

            var dimensions = options.Dimensions;
            var states = new RagEmbeddingItemState[inputs.Count];
            var vectors = new IReadOnlyList<float>?[inputs.Count];
            var reasons = new int[inputs.Count];
            var unitByText = new Dictionary<string, int>(StringComparer.Ordinal);
            var texts = new List<string>();
            var unitInputs = new List<List<int>>();

            for (var i = 0; i < inputs.Count; i++)
            {
                var input = inputs[i];

                if (RagEmbeddingText.IsUsableVector(input.ExistingVector, dimensions))
                {
                    states[i] = RagEmbeddingItemState.Existing;
                    vectors[i] = input.ExistingVector;
                    continue;
                }

                states[i] = RagEmbeddingItemState.Pending;

                if (string.IsNullOrWhiteSpace(input.Text))
                {
                    reasons[i] = (int)RagEmbeddingWarningCode.EmptyInput;
                    continue;
                }

                var text = RagEmbeddingText.Sanitise(RagEmbeddingText.Truncate(input.Text, options.MaxInputChars));

                if (!unitByText.TryGetValue(text, out var unit))
                {
                    unit = texts.Count;
                    unitByText[text] = unit;
                    texts.Add(text);
                    unitInputs.Add([]);
                }

                unitInputs[unit].Add(i);
            }

            var run = new RagEmbeddingRun(texts, unitInputs);

            if (texts.Count > 0 && !options.IsConfigured)
            {
                run.Stop(RagEmbeddingWarningCode.NotConfigured);
            }

            var batches = RagEmbeddingBatchPlanner.Plan(
                [.. texts.Select(t => t.Length)], Math.Max(1, options.BatchSize), Math.Max(1, options.MaxBatchChars));

            if (run.StopReason is null && batches.Count > 0)
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "Embedding {Texts} text(s) in {Batches} batched request(s) of up to {BatchSize}, concurrency {Concurrency}, model {Model}.",
                        texts.Count, batches.Count, options.BatchSize, options.Concurrency, options.Model);
                }

                var cursor = -1;
                var workers = Enumerable.Range(0, Math.Min(Math.Max(1, options.Concurrency), batches.Count))
                    .Select(_ => Task.Run(async () =>
                    {
                        while (true)
                        {
                            var next = Interlocked.Increment(ref cursor);

                            if (next >= batches.Count)
                            {
                                return;
                            }

                            await ProcessAsync(run, batches[next], inputs, onBatch, cancellationToken)
                                .ConfigureAwait(false);
                        }
                    }, CancellationToken.None));

                await Task.WhenAll(workers).ConfigureAwait(false);
            }

            for (var unit = 0; unit < texts.Count; unit++)
            {
                var vector = run.Vectors[unit];
                var reason = run.Reasons[unit] != 0
                    ? run.Reasons[unit]
                    : (int)(run.StopReason ?? RagEmbeddingWarningCode.EngineFailing);

                foreach (var index in unitInputs[unit])
                {
                    if (vector is not null)
                    {
                        states[index] = RagEmbeddingItemState.Embedded;
                        vectors[index] = vector;
                    }
                    else
                    {
                        reasons[index] = reason;
                    }
                }
            }

            return BuildResult(inputs, states, vectors, reasons, run, cancellationToken);
        }

        public static RagEmbeddingClient Create(RagEmbeddingOptions options, ILogger? logger = null)
        {
            return new RagEmbeddingClient(options, logger);
        }

        public void Dispose()
        {
            if (ownsHttp)
            {
                http.Dispose();
            }
        }

        private static HttpClient CreateHttpClient()
        {
            return new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false })
            {
                Timeout = Timeout.InfiniteTimeSpan
            };
        }

        private RagEmbeddingResult BuildResult(
            IReadOnlyList<RagEmbeddingInput> inputs,
            RagEmbeddingItemState[] states,
            IReadOnlyList<float>?[] vectors,
            int[] reasons,
            RagEmbeddingRun run,
            CancellationToken cancellationToken)
        {
            var items = new List<RagEmbeddingItem>(inputs.Count);
            var counts = new SortedDictionary<int, int>();

            for (var i = 0; i < inputs.Count; i++)
            {
                if (states[i] == RagEmbeddingItemState.Pending)
                {
                    counts[reasons[i]] = counts.GetValueOrDefault(reasons[i]) + 1;
                    items.Add(new RagEmbeddingItem(inputs[i].Key, states[i], null,
                        (RagEmbeddingWarningCode)reasons[i]));
                }
                else
                {
                    items.Add(new RagEmbeddingItem(inputs[i].Key, states[i], vectors[i], null));
                }
            }

            var warnings = counts
                .Select(c => new RagEmbeddingWarning((RagEmbeddingWarningCode)c.Key,
                    messages[(RagEmbeddingWarningCode)c.Key], c.Value))
                .ToList();

            foreach (var warning in warnings)
            {
                logger.LogWarning("Embedding warning {Code}: {Message} ({Count} text(s) pending)",
                    warning.Code, warning.Message, warning.Count);
            }

            var stop = run.StopReason;

            return new RagEmbeddingResult(
                items,
                warnings,
                run.RequestCount,
                stop == RagEmbeddingWarningCode.Cancelled ||
                (cancellationToken.IsCancellationRequested && warnings.Count > 0),
                run.RetryAfter);
        }

        private async Task ProcessAsync(
            RagEmbeddingRun run, List<int> units,
            IReadOnlyList<RagEmbeddingInput> inputs,
            Func<IReadOnlyList<RagEmbeddingItem>, CancellationToken, Task>? onBatch,
            CancellationToken cancellationToken)
        {
            var stopped = run.StopReason;

            if (stopped is not null)
            {
                return;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                run.Stop(RagEmbeddingWarningCode.Cancelled);
                return;
            }

            var attempt = await SendAsync([.. units.Select(u => run.Texts[u])], run, cancellationToken)
                .ConfigureAwait(false);

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (attempt.Kind)
            {
                case RagEmbeddingAttemptKind.Ok:
                    Apply(run, units, attempt.Parsed!);

                    if (onBatch is null)
                    {
                        return;
                    }

                    var obtained = units
                        .Where(u => run.Vectors[u] is not null)
                        .SelectMany(u => run.InputIndexes[u]
                            .Select(i =>
                                new RagEmbeddingItem(inputs[i].Key, RagEmbeddingItemState.Embedded, run.Vectors[u],
                                    null)))
                        .ToList();

                    if (obtained.Count > 0)
                    {
                        await onBatch(obtained, cancellationToken).ConfigureAwait(false);
                    }

                    return;
                case RagEmbeddingAttemptKind.Unauthorized:
                    run.Stop(RagEmbeddingWarningCode.Unauthorized);
                    return;
                case RagEmbeddingAttemptKind.RateLimited:
                    run.NoteRetryAfter(attempt.RetryAfter);
                    run.Stop(RagEmbeddingWarningCode.RateLimited);
                    return;
                case RagEmbeddingAttemptKind.Unreachable:
                    run.Stop(RagEmbeddingWarningCode.Unreachable);
                    return;
                case RagEmbeddingAttemptKind.Cancelled:
                    run.Stop(RagEmbeddingWarningCode.Cancelled);
                    return;
                case RagEmbeddingAttemptKind.ClientError:
                    FailBatch(run, units, RagEmbeddingWarningCode.ClientError);
                    return;
            }

            if (units.Count == 1)
            {
                FailBatch(run, units, SplittableReason(attempt.Kind));
                return;
            }

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("A batch of {Count} text(s) failed ({Reason}); retrying as two halves.",
                    units.Count, attempt.Kind);
            }

            var half = units.Count / 2;
            await ProcessAsync(run, [.. units.Take(half)], inputs, onBatch, cancellationToken).ConfigureAwait(false);
            await ProcessAsync(run, [.. units.Skip(half)], inputs, onBatch, cancellationToken).ConfigureAwait(false);
        }

        private static RagEmbeddingWarningCode SplittableReason(RagEmbeddingAttemptKind kind)
        {
            return kind switch
            {
                RagEmbeddingAttemptKind.Timeout => RagEmbeddingWarningCode.Timeout,
                RagEmbeddingAttemptKind.TooLarge => RagEmbeddingWarningCode.ClientError,
                RagEmbeddingAttemptKind.Malformed => RagEmbeddingWarningCode.ResponseMalformed,
                RagEmbeddingAttemptKind.CountMismatch => RagEmbeddingWarningCode.ResponseCountMismatch,
                RagEmbeddingAttemptKind.IndexInvalid => RagEmbeddingWarningCode.ResponseIndexInvalid,
                _ => RagEmbeddingWarningCode.ServerError
            };
        }

        private void FailBatch(RagEmbeddingRun run, IReadOnlyList<int> units, RagEmbeddingWarningCode reason)
        {
            foreach (var unit in units)
            {
                run.Fail(unit, reason);
            }

            var failures = run.Failed();

            if (options.MaxConsecutiveFailures > 0 && failures >= options.MaxConsecutiveFailures)
            {
                run.Stop(RagEmbeddingWarningCode.EngineFailing);
            }
        }

        private static void Apply(RagEmbeddingRun run, List<int> units, RagEmbeddingParseResult parsed)
        {
            var anyVector = false;

            for (var i = 0; i < units.Count; i++)
            {
                if (parsed.Vectors[i] is { } vector)
                {
                    run.Vectors[units[i]] = vector;
                    anyVector = true;
                }
                else
                {
                    run.Fail(units[i], parsed.ItemFailures[i] ?? RagEmbeddingWarningCode.ResponseMalformed);
                }
            }

            if (anyVector)
            {
                run.Succeeded();
            }
            else
            {
                run.Failed();
            }
        }

        private async Task<RagEmbeddingAttempt> SendAsync(
            List<string> texts, RagEmbeddingRun run, CancellationToken cancellationToken)
        {
            var state = new RagEmbeddingRetryState(
                RagEmbeddingRequestBody.Build(options, texts),
                texts.Count,
                texts.Count > 1 ? options.MaxSplittableServerErrorRetries : options.MaxServerErrorRetries,
                run);

            var context = ResilienceContextPool.Shared.Get(cancellationToken);
            context.Properties.Set(RagEmbeddingRetryState.Key, state);

            try
            {
                var attempt = await pipeline.ExecuteAsync(AttemptOnceAsync, context, state).ConfigureAwait(false);

                return attempt;
            }
            catch (OperationCanceledException)
            {
                return new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Cancelled);
            }
            finally
            {
                ResilienceContextPool.Shared.Return(context);
            }
        }

        private async ValueTask<RagEmbeddingAttempt> AttemptOnceAsync(ResilienceContext context,
            RagEmbeddingRetryState state)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                return new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Cancelled);
            }

            state.Run.CountRequest();

            return await AttemptAsync(state.Body, state.TextCount, context.CancellationToken).ConfigureAwait(false);
        }

        private ResiliencePipeline<RagEmbeddingAttempt> BuildPipeline(TimeProvider pipelineTime)
        {
            var attempts = Math.Max(1, new[]
            {
                options.MaxTransportRetries, options.MaxRateLimitRetries, options.MaxServerErrorRetries,
                options.MaxSplittableServerErrorRetries
            }.Max());

            return new ResiliencePipelineBuilder<RagEmbeddingAttempt> { TimeProvider = pipelineTime }
                .AddRetry(new RetryStrategyOptions<RagEmbeddingAttempt>
                {
                    MaxRetryAttempts = attempts,
                    Delay = options.BaseDelay,
                    MaxDelay = options.MaxDelay,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = options.UseJitter,
                    ShouldHandle = args => ValueTask.FromResult(ShouldRetry(args)),
                    DelayGenerator = args => ValueTask.FromResult(
                        args.Outcome.Result is { Kind: RagEmbeddingAttemptKind.RateLimited, RetryAfter: { } retryAfter }
                            ? (TimeSpan?)retryAfter
                            : null),
                    OnRetry = args =>
                    {
                        if (logger.IsEnabled(LogLevel.Debug))
                        {
                            logger.LogDebug(
                                "Embedding request will be retried after {Reason}, waiting {Seconds} second(s).",
                                args.Outcome.Result?.Kind, args.RetryDelay.TotalSeconds);
                        }

                        return ValueTask.CompletedTask;
                    }
                })
                .Build();
        }

        private bool ShouldRetry(RetryPredicateArguments<RagEmbeddingAttempt> args)
        {
            if (args.Outcome.Result is not { } attempt
                || !args.Context.Properties.TryGetValue(RagEmbeddingRetryState.Key, out var state))
            {
                return false;
            }

            Action count;

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (attempt.Kind)
            {
                case RagEmbeddingAttemptKind.Unreachable when state.TransportRetries < options.MaxTransportRetries:
                case RagEmbeddingAttemptKind.Timeout
                    when state.TextCount == 1 && state.TransportRetries < options.MaxTransportRetries:
                    count = () => state.TransportRetries++;
                    break;
                case RagEmbeddingAttemptKind.RateLimited when state.RateRetries < options.MaxRateLimitRetries
                                                              && (attempt.RetryAfter ?? TimeSpan.Zero) <=
                                                              options.MaxRetryAfter:
                    count = () => state.RateRetries++;
                    break;
                case RagEmbeddingAttemptKind.ServerError when state.ServerRetries < state.ServerLimit:
                    count = () => state.ServerRetries++;
                    break;
                default:
                    return false;
            }

            count();

            return true;
        }

        private async Task<RagEmbeddingAttempt> AttemptAsync(
            byte[] body, int expectedCount, CancellationToken cancellationToken)
        {
            using var timeoutSource = new CancellationTokenSource(
                options.RequestTimeout > TimeSpan.Zero ? options.RequestTimeout : Timeout.InfiniteTimeSpan,
                timeProvider);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken, timeoutSource.Token);

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, options.EmbeddingsUri);
                request.Content = new ByteArrayContent(body);

                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json")
                    { CharSet = "utf-8" };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using var response = await http
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token)
                    .ConfigureAwait(false);

                var status = (int)response.StatusCode;

                if (response.IsSuccessStatusCode)
                {
                    var bytes = await ReadBoundedAsync(response, linked.Token).ConfigureAwait(false);

                    if (bytes is null)
                    {
                        return new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Malformed);
                    }

                    var parsed = RagEmbeddingResponseParser.Parse(bytes, expectedCount, options.Dimensions);

                    return parsed.Kind switch
                    {
                        RagEmbeddingParseKind.Ok => new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Ok, null, parsed),
                        RagEmbeddingParseKind.CountMismatch => new RagEmbeddingAttempt(RagEmbeddingAttemptKind
                            .CountMismatch),
                        RagEmbeddingParseKind.IndexInvalid => new RagEmbeddingAttempt(RagEmbeddingAttemptKind
                            .IndexInvalid),
                        _ => new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Malformed)
                    };
                }

                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug("Embedding request answered HTTP {Status}.", status);
                }

                return response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Unauthorized),
                    HttpStatusCode.TooManyRequests =>
                        new RagEmbeddingAttempt(RagEmbeddingAttemptKind.RateLimited, RetryAfterOf(response)),
                    _ when status >= 500 => new RagEmbeddingAttempt(RagEmbeddingAttemptKind.ServerError),
                    HttpStatusCode.RequestTimeout => new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Timeout),
                    HttpStatusCode.RequestEntityTooLarge => new RagEmbeddingAttempt(RagEmbeddingAttemptKind.TooLarge),
                    _ => new RagEmbeddingAttempt(RagEmbeddingAttemptKind.ClientError)
                };
            }
            catch (OperationCanceledException)
            {
                return cancellationToken.IsCancellationRequested
                    ? new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Cancelled)
                    : new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Timeout);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug("Embedding request failed in transport ({ExceptionType}).", ex.GetType().Name);
                }

                return new RagEmbeddingAttempt(RagEmbeddingAttemptKind.Unreachable);
            }
        }

        private TimeSpan? RetryAfterOf(HttpResponseMessage response)
        {
            var header = response.Headers.RetryAfter;

            if (header?.Delta is { } delta)
            {
                return delta < TimeSpan.Zero ? TimeSpan.Zero : delta;
            }

            if (header?.Date is not { } date)
            {
                return null;
            }

            var wait = date - timeProvider.GetUtcNow();

            return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
        }

        private async Task<byte[]?> ReadBoundedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            if (response.Content.Headers.ContentLength > options.MaxResponseBytes)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var memory = new MemoryStream();
            var buffer = new byte[81920];

            while (true)
            {
                var read = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);

                if (read == 0)
                {
                    return memory.ToArray();
                }

                if (memory.Length + read > options.MaxResponseBytes)
                {
                    return null;
                }

                await memory.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            }
        }
    }
}