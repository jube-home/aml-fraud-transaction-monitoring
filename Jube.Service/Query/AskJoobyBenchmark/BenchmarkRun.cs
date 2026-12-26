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
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Routing;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetAskJoobyBenchmarkSeedTenantQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Service.Agent.Models;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public sealed class BenchmarkRun(BenchmarkRunServices services, IChatClient chatClient, string userName)
    {
        public async Task<BenchmarkRunOutcome> RunAsync(AskJoobyBenchmarkInstance instance, CancellationToken token)
        {
            var limits = services.Limits;
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                services.ConnectionString, services.Log);

            var refusal = await DemonstrationCheckAsync(instance).ConfigureAwait(false);

            var instances = new AskJoobyBenchmarkInstanceRepository(dbContext);
            var results = new AskJoobyBenchmarkAskResultRepository(dbContext);

            if (refusal is not null)
            {
                return new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Failed, AskJoobyBenchmarkStopCause.Failed,
                    refusal);
            }

            var corpus = GoldenCorpus.Load();
            var ragBuild = (await new Jube.Data.Query.GetRagBuildStampQuery.GetRagBuildStampQuery(dbContext)
                .ExecuteAsync(token).ConfigureAwait(false)).Stamp;

            var snapshot = BenchmarkSettings.For(EnvironmentValue, instance, limits);
            var cache = new ExemplarEmbeddingCache();

            var selectedAreas = Split(instance.AreaIds).Select(short.Parse).ToHashSet();
            var selectedAsks = Split(instance.AskIds).ToHashSet(StringComparer.Ordinal);

            var asks = corpus.Asks
                .Where(w => (selectedAreas.Count == 0 || selectedAreas.Contains(BenchmarkAreas.IdOf(w.Area)))
                            && (selectedAsks.Count == 0 || selectedAsks.Contains(w.Id)))
                .ToList();

            var plan = new List<(GoldenAsk Ask, short Repeat)>();

            for (short repeat = 1; repeat <= Math.Max(1, (int)instance.Repeats); repeat++)
            {
                plan.AddRange(asks.Select(s => (s, repeat)));
            }

            plan = [.. plan.Take(Math.Min(instance.MaxAsks, limits.MaxAsks))];

            var recorded = await results.GetAllByInstanceAsync(instance.Id, token).ConfigureAwait(false);

            if (recorded.Count > 0 && BuildChanged(instance, GoldenCorpus.Hash(), ragBuild, snapshot.Stamp))
            {
                return new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Failed, AskJoobyBenchmarkStopCause.Failed,
                    AskJoobyBenchmarkError.BuildChanged);
            }

            await instances.UpdateStartedAsync(instance.Id, plan.Count, 0, GoldenCorpus.Hash(), ragBuild,
                snapshot.Stamp, token).ConfigureAwait(false);

            var scored = recorded.Select(s => (s.AskId, s.Repeat)).ToHashSet();
            var done = recorded.Count;
            var passed = recorded.Count(c => c.Passed == 1);
            var errored = recorded.Count(c => c.ErrorKindId != 0);
            var consecutive = recorded.OrderByDescending(o => o.Id).TakeWhile(w => w.ErrorKindId != 0).Count();
            var inputTokens = recorded.Sum(s => s.InputTokens);
            var outputTokens = recorded.Sum(s => s.OutputTokens);

            if (recorded.Count > 0 && plan.Count > 0)
            {
                await instances.UpdateProgressAsync(instance.Id, Math.Min(1d, done / (double)plan.Count), done, passed,
                    errored, 0, 0, 0, inputTokens, outputTokens, token).ConfigureAwait(false);
            }

            if (consecutive >= limits.ConsecutiveErrorStop)
            {
                return EndpointUnavailable();
            }

            foreach (var (ask, repeat) in plan.Where(w => !scored.Contains((w.Ask.Id, w.Repeat))))
            {
                await PlatformHoldGate.WaitWithinRunAsync(JobWakeNames.AskJoobyBenchmark, token).ConfigureAwait(false);

                token.ThrowIfCancellationRequested();

                if (inputTokens + outputTokens >= instance.MaxTokens)
                {
                    return new BenchmarkRunOutcome(AskJoobyBenchmarkStatus.Succeeded,
                        AskJoobyBenchmarkStopCause.BudgetExhausted, null);
                }

                var attempt = await RunAskAsync(dbContext, ask, snapshot, cache, ragBuild, token).ConfigureAwait(false);

                if (attempt.Error.Kind != AskJoobyBenchmarkAskError.None
                    && ProviderErrorClassifier.IsRetryable(attempt.Error.Kind))
                {
                    await Task.Delay(TimeSpan.FromSeconds(limits.RetryBackoffSeconds), token).ConfigureAwait(false);

                    attempt = await RunAskAsync(dbContext, ask, snapshot, cache, ragBuild, token).ConfigureAwait(false);
                }

                var record = attempt.Record;
                var score = BenchmarkAskScorer.Score(ask, record, KindOf);
                var isError = attempt.Error.Kind != AskJoobyBenchmarkAskError.None;

                await results.InsertAsync(new AskJoobyBenchmarkAskResult
                {
                    AskJoobyBenchmarkInstanceId = instance.Id,
                    AskId = ask.Id,
                    CapabilityId = ask.CapabilityId,
                    AreaId = BenchmarkAreas.IdOf(ask.Area),
                    Repeat = repeat,
                    Passed = (short)(record.Passed && !isError ? 1 : 0),
                    ErrorKindId = (short)attempt.Error.Kind,
                    StopReasonId = StopReasonId(record.StopReason),
                    ExpectedToolsTotal = score.ExpectedToolsTotal,
                    ExpectedToolsCalled = score.ExpectedToolsCalled,
                    ToolCalls = score.ToolCalls,
                    FailedToolCalls = score.FailedToolCalls,
                    UnexpectedWriteCalls = score.UnexpectedWriteCalls,
                    RagSearches = record.RagSearches,
                    Delegations = record.Delegations,
                    ModelCalls = record.ModelCalls,
                    InputTokens = record.InputTokens,
                    OutputTokens = record.OutputTokens,
                    DurationMs = record.DurationMs,
                    PeakHealthLevelId = EnumId<TurnHealthLevel>(record.PeakHealthLevel) ?? 0,
                    PeakHealthEffortId = EnumId<TurnEffortGrade>(record.PeakHealthEffort),
                    RoutedAgentType = string.IsNullOrEmpty(record.RoutedAgentType) ? null : record.RoutedAgentType,
                    RouteMatched = score.RouteMatched is { } matched ? (short)(matched ? 1 : 0) : null,
                    FailureIds = record.FailureKinds.Count == 0
                        ? null
                        : string.Join(",", record.FailureKinds.Select(s => (int)s)),
                    AnswerExcerpt = record.AnswerExcerpt.Length > 700
                        ? record.AnswerExcerpt[..700]
                        : record.AnswerExcerpt,
                    AskJoobyConversationId = record.ConversationId,
                    CreatedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);

                done++;
                inputTokens += record.InputTokens;
                outputTokens += record.OutputTokens;

                if (isError)
                {
                    errored++;
                    consecutive++;
                }
                else
                {
                    consecutive = 0;

                    if (record.Passed)
                    {
                        passed++;
                    }
                }

                await instances.UpdateProgressAsync(instance.Id, done / (double)plan.Count, done, passed, errored, 0, 0,
                    0, inputTokens, outputTokens, token).ConfigureAwait(false);

                if (consecutive >= limits.ConsecutiveErrorStop)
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

        private async Task<AskAttempt> RunAskAsync(DbContext dbContext, GoldenAsk ask,
            AskJooby.Settings.AskJoobySettingsSnapshot snapshot, ExemplarEmbeddingCache cache, string ragBuild,
            CancellationToken token)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(services.Limits.AskTimeoutSeconds));

            var options = new GoldenRunOptions(userName, chatClient, null, services.Embedder, cache, snapshot,
                services.Environment, services.ConnectionString, services.Log, services.Localizers,
                services.ChangeBus, services.Reranker, AskJoobyConversationOrigin.Benchmark, "live", null);

            var watch = Stopwatch.StartNew();

            try
            {
                var record = await new GoldenAskRunner(dbContext).RunAsync(ask, options, limit.Token)
                    .ConfigureAwait(false);

                var error = record.StopReason == nameof(AskJoobyRunStopReason.Error)
                    ? new ProviderErrorResult(AskJoobyBenchmarkAskError.Transport, null, null)
                    : new ProviderErrorResult(AskJoobyBenchmarkAskError.None, null, null);

                return new AskAttempt(record, error);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                services.Log.Warn($"BenchmarkRun: ask {ask.Id} ended in an error of type {ex.GetType().Name}.");

                var error = ProviderErrorClassifier.Classify(ex, limit.IsCancellationRequested);

                var record = new GoldenRunRecord
                {
                    AskId = ask.Id, CapabilityId = ask.CapabilityId, Area = ask.Area, Mode = "live",
                    RagBuild = ragBuild, StopReason = nameof(AskJoobyRunStopReason.Error),
                    DurationMs = watch.ElapsedMilliseconds
                };

                return new AskAttempt(record, error);
            }
        }

        private static bool BuildChanged(AskJoobyBenchmarkInstance instance, string corpusHash, string? ragBuild,
            string? settingsStamp)
        {
            return Differs(instance.CorpusHash, corpusHash) || Differs(instance.RagBuild, ragBuild)
                                                            || Differs(instance.SettingsStamp, settingsStamp);

            static bool Differs(string? recorded, string? current)
            {
                return recorded is not null && !string.Equals(recorded, current, StringComparison.Ordinal);
            }
        }

        private async Task<AskJoobyBenchmarkError?> DemonstrationCheckAsync(AskJoobyBenchmarkInstance instance)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                services.ConnectionString, services.Log);

            var seed = await new GetAskJoobyBenchmarkSeedTenantQuery(dbContext).ExecuteAsync(CancellationToken.None)
                .ConfigureAwait(false);

            if (seed.TenantRegistryId is null)
            {
                return AskJoobyBenchmarkError.DemonstrationDataMissing;
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, instance.CreatedUser,
                CancellationToken.None).ConfigureAwait(false);

            return tenant == seed.TenantRegistryId ? null : AskJoobyBenchmarkError.StarterNotInDemonstrationTenant;
        }

        private string? EnvironmentValue(string key)
        {
            return services.Environment.AppSettings(key);
        }

        private static OperationKind? KindOf(string tool)
        {
            return ServiceToolCatalogue.All.FirstOrDefault(f => f.Name == tool)?.Kind;
        }

        private static short? StopReasonId(string name)
        {
            return Enum.TryParse<AskJoobyRunStopReason>(name, out var reason) ? (short)reason : null;
        }

        private static short? EnumId<T>(string name) where T : struct, Enum
        {
            return Enum.TryParse<T>(name, out var value) ? (short)Convert.ToInt32(value) : null;
        }

        private static string[] Split(string? list)
        {
            return string.IsNullOrWhiteSpace(list)
                ? []
                : list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private sealed record AskAttempt(GoldenRunRecord Record, ProviderErrorResult Error);
    }
}