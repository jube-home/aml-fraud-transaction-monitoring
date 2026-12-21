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

using Jube.AskJooby.Reasoning.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Interfaces;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public sealed class CompatibilityRun(
        BenchmarkRunServices services,
        IChatClient chatClient,
        IReadOnlyList<ICompatibilityProbe> probes,
        IReadOnlyList<AITool> toolbox,
        string rootInstructions,
        string leafInstructions)
    {
        public async Task<BenchmarkRunOutcome> RunAsync(AskJoobyBenchmarkInstance instance, int? contextWindowTokens,
            CancellationToken token)
        {
            var limits = services.Limits;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                services.ConnectionString, services.Log);

            var instances = new AskJoobyBenchmarkInstanceRepository(dbContext);
            var rows = new AskJoobyBenchmarkProbeResultRepository(dbContext);

            var snapshot = BenchmarkSettings.For(key => services.Environment.AppSettings(key), instance, limits);
            var tokens = new ProbeTokenCounter();

            var context = new ProbeContext(chatClient, instance.Model, (ThinkingDialect)instance.ThinkingDialectId,
                instance.EnableThinking == 1, instance.ThinkingEffort, instance.Temperature, instance.MaxOutputTokens,
                snapshot.Int32("AskJoobyMaxOutputTokens"), contextWindowTokens, toolbox, rootInstructions,
                leafInstructions, limits, tokens);

            await instances.UpdateStartedAsync(instance.Id, 0, probes.Count, GoldenCorpus.Hash(), string.Empty,
                snapshot.Stamp, token).ConfigureAwait(false);

            var recorded = await rows.GetByInstanceAsync(instance.Id, token).ConfigureAwait(false);
            var probed = recorded.Select(s => (int)s.ProbeId).ToHashSet();
            var passed = recorded.Count(c => c.OutcomeId == (short)AskJoobyProbeOutcome.Passed);
            var warned = recorded.Count(c => c.OutcomeId == (short)AskJoobyProbeOutcome.Warning);
            var failed = recorded.Count(c => c.OutcomeId is (short)AskJoobyProbeOutcome.Failed
                or (short)AskJoobyProbeOutcome.Errored);
            var priorInput = recorded.Sum(s => s.InputTokens);
            var priorOutput = recorded.Sum(s => s.OutputTokens);
            var consecutive = recorded.OrderByDescending(o => o.Id)
                .TakeWhile(w => w.OutcomeId == (short)AskJoobyProbeOutcome.Errored).Count();
            var skipRest = recorded.Any(a => a.ProbeId == (short)AskJoobyCompatibilityProbe.EndpointReachable
                                             && a.OutcomeId is (short)AskJoobyProbeOutcome.Failed
                                                 or (short)AskJoobyProbeOutcome.Errored);
            var index = recorded.Count;

            if (recorded.Count > 0)
            {
                await instances.UpdateProgressAsync(instance.Id, Math.Min(1d, index / (double)probes.Count), 0, 0, 0,
                    passed, warned, failed, priorInput, priorOutput, token).ConfigureAwait(false);
            }

            if (consecutive >= limits.ConsecutiveErrorStop)
            {
                return EndpointUnavailable();
            }

            foreach (var probe in probes.Where(w => !probed.Contains((int)w.Id)))
            {
                index++;

                await PlatformHoldGate.WaitWithinRunAsync(JobWakeNames.AskJoobyBenchmark, token).ConfigureAwait(false);

                token.ThrowIfCancellationRequested();

                var result = skipRest
                    ? new ProbeResult(AskJoobyProbeOutcome.Skipped)
                    : await probe.RunAsync(context, token).ConfigureAwait(false);

                await rows.InsertAsync(new AskJoobyBenchmarkProbeResult
                {
                    AskJoobyBenchmarkInstanceId = instance.Id,
                    ProbeId = (short)probe.Id,
                    OutcomeId = (short)result.Outcome,
                    Blocking = (short)(probe.Blocking ? 1 : 0),
                    ObservedId = (short?)result.ObservedId,
                    ObservedValue = result.ObservedValue,
                    HttpStatus = result.HttpStatus,
                    Sample = result.Sample,
                    InputTokens = result.InputTokens,
                    OutputTokens = result.OutputTokens,
                    DurationMs = result.DurationMs,
                    CreatedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);

                switch (result.Outcome)
                {
                    case AskJoobyProbeOutcome.Passed:
                        passed++;

                        break;
                    case AskJoobyProbeOutcome.Warning:
                        warned++;

                        break;
                    case AskJoobyProbeOutcome.Failed or AskJoobyProbeOutcome.Errored:
                        failed++;

                        break;
                }

                consecutive = result.Outcome == AskJoobyProbeOutcome.Errored ? consecutive + 1 : 0;

                if (probe.Id == AskJoobyCompatibilityProbe.EndpointReachable
                    && result.Outcome is AskJoobyProbeOutcome.Failed or AskJoobyProbeOutcome.Errored)
                {
                    skipRest = true;
                }

                await instances.UpdateProgressAsync(instance.Id, index / (double)probes.Count, 0, 0, 0, passed, warned,
                    failed, priorInput + tokens.Input, priorOutput + tokens.Output, token).ConfigureAwait(false);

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
    }
}