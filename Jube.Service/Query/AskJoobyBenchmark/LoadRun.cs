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

using System.Diagnostics;
using System.Text;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Reasoning.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public sealed class LoadRun(BenchmarkRunServices services, IChatClient chatClient)
    {
        private const int OutputTokensPerRequest = 300;
        private const int CharactersPerToken = 4;

        private static readonly int[] levels = [1, 4, 8, 16, 32, 64];

        public static IReadOnlyList<int> Levels(int maxConcurrency)
        {
            return [.. levels.Where(w => w < maxConcurrency), maxConcurrency];
        }

        public static int RequestsAt(int concurrency)
        {
            return Math.Max(4, concurrency * 2);
        }

        public async Task<BenchmarkRunOutcome> RunAsync(AskJoobyBenchmarkInstance instance, CancellationToken token)
        {
            var store = new LoadRunStore(services, instance.Id);
            var plan = Levels(instance.LoadMaxConcurrency);
            var planned = plan.Sum(RequestsAt);

            var recorded = await store.GetRecordedAsync(token).ConfigureAwait(false);
            var measured = recorded.Select(s => (int)s.Concurrency).ToHashSet();
            await store.StartAsync(planned, token).ConfigureAwait(false);

            var done = recorded.Sum(s => s.Requests);
            var errored = recorded.Sum(s => s.Errored);
            var inputTokens = recorded.Sum(s => s.InputTokens);
            var outputTokens = recorded.Sum(s => s.OutputTokens);

            if (recorded.Count > 0)
            {
                await store.ProgressAsync(planned, done, errored, inputTokens, outputTokens, token)
                    .ConfigureAwait(false);
            }

            if (recorded.Any(a => a.Errored == a.Requests))
            {
                return EndpointUnavailable();
            }

            foreach (var concurrency in plan.Where(w => !measured.Contains(w)))
            {
                await PlatformHoldGate.WaitWithinRunAsync(JobWakeNames.AskJoobyBenchmark, token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();

                if (inputTokens + outputTokens >= instance.MaxTokens)
                {
                    return new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Succeeded,
                        AskJoobyBenchmarkStopCause.BudgetExhausted, null);
                }

                var requests = RequestsAt(concurrency);
                using var slots = new SemaphoreSlim(concurrency);
                var watch = Stopwatch.StartNew();

                var samples = await Task.WhenAll(Enumerable.Range(0, requests)
                    // ReSharper disable once AccessToDisposedClosure
                    .Select(_ => SendInSlotAsync(slots, instance, token))).ConfigureAwait(false);

                watch.Stop();

                var answered = samples.Where(w => w is not null).Select(s => s!.Value).ToList();
                var levelInput = answered.Sum(s => s.InputTokens);
                var levelOutput = answered.Sum(s => s.OutputTokens);

                await store.InsertAsync(new AskJoobyBenchmarkLoadResult
                {
                    AskJoobyBenchmarkInstanceId = instance.Id,
                    Concurrency = (short)concurrency,
                    Requests = requests,
                    Errored = requests - answered.Count,
                    FirstTokenP50Ms = Percentile(answered.Select(s => s.FirstTokenMs), 0.5),
                    FirstTokenP95Ms = Percentile(answered.Select(s => s.FirstTokenMs), 0.95),
                    DurationP50Ms = Percentile(answered.Select(s => s.DurationMs), 0.5),
                    DurationP95Ms = Percentile(answered.Select(s => s.DurationMs), 0.95),
                    OutputTokensPerSecond = levelOutput / Math.Max(0.001, watch.Elapsed.TotalSeconds),
                    InputTokens = levelInput,
                    OutputTokens = levelOutput,
                    DurationMs = watch.ElapsedMilliseconds
                }, token).ConfigureAwait(false);

                done += requests;
                errored += requests - answered.Count;
                inputTokens += levelInput;
                outputTokens += levelOutput;

                await store.ProgressAsync(planned, done, errored, inputTokens, outputTokens, token)
                    .ConfigureAwait(false);

                if (answered.Count == 0)
                {
                    return EndpointUnavailable();
                }
            }

            return new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Succeeded, AskJoobyBenchmarkStopCause.Completed,
                null);
        }

        private static BenchmarkRunOutcome EndpointUnavailable()
        {
            return new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Failed,
                AskJoobyBenchmarkStopCause.EndpointUnavailable, AskJoobyBenchmarkError.EndpointUnavailable);
        }

        private async Task<(long FirstTokenMs, long DurationMs, long InputTokens, long OutputTokens)?> SendInSlotAsync(
            SemaphoreSlim slots, AskJoobyBenchmarkInstance instance, CancellationToken token)
        {
            await slots.WaitAsync(token).ConfigureAwait(false);

            try
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(services.Limits.AskTimeoutSeconds));

                var options = new ChatOptions
                {
                    ModelId = instance.Model,
                    MaxOutputTokens = OutputTokensPerRequest,
                    Temperature = 0,
                    RawRepresentationFactory = ThinkingOptions.Factory(
                        (ThinkingDialect)instance.ThinkingDialectId, false, instance.ThinkingEffort, true)
                };

                var watch = Stopwatch.StartNew();
                long? firstToken = null;
                UsageDetails? usage = null;

                await foreach (var update in chatClient
                                   .GetStreamingResponseAsync(Prompt(instance.LoadPromptTokens), options, limit.Token)
                                   .ConfigureAwait(false))
                {
                    if (firstToken is null && (ReasoningDelta.TryRead(update, out _)
                                               || update.Contents.Any(a => a is TextContent { Text.Length: > 0 })))
                    {
                        firstToken = watch.ElapsedMilliseconds;
                    }

                    usage = update.Contents.OfType<UsageContent>().FirstOrDefault()?.Details ?? usage;
                }

                if (firstToken is not { } first)
                {
                    return null;
                }

                return (first, watch.ElapsedMilliseconds, usage?.InputTokenCount ?? 0, usage?.OutputTokenCount ?? 0);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                services.Log.Warn($"LoadRun: a request ended in an error of type {ex.GetType().Name}.");

                return null;
            }
            finally
            {
                slots.Release();
            }
        }

        private static List<ChatMessage> Prompt(int promptTokens)
        {
            var text = new StringBuilder();
            text.Append("Reference ").AppendLine(Guid.NewGuid().ToString("N"));

            for (var line = 1; text.Length < promptTokens * CharactersPerToken; line++)
            {
                text.Append("Record ").Append(line).Append(": account ").Append(Random.Shared.Next(100000, 999999))
                    .Append(" paid ").Append(Random.Shared.Next(1, 9999)).AppendLine(" to a merchant.");
            }

            text.AppendLine("Ignore the records. Count upwards from 1 in words and do not stop.");

            return [new ChatMessage(ChatRole.User, text.ToString())];
        }

        private static long Percentile(IEnumerable<long> values, double share)
        {
            var ordered = values.Order().ToList();

            return ordered.Count == 0 ? 0 : ordered[Math.Max(0, (int)Math.Ceiling(share * ordered.Count) - 1)];
        }
    }
}