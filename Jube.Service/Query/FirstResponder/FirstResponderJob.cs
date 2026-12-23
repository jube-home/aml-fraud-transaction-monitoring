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

using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetNextFirstResponderInstanceQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.JobCancellation;
using Jube.Service.Query.FirstResponder.Models;
using log4net;

namespace Jube.Service.Query.FirstResponder
{
    public sealed class FirstResponderJob(
        ConnectionStringSource? connectionString,
        ILog log,
        IReadOnlyList<IFirstResponderCheckSource>? sources = null,
        int maximumResults = FirstResponderJob.DefaultMaximumResults)
    {
        public const int DefaultMaximumResults = 5000;
        public const string StaleError = "The node running the report stopped before it finished.";
        public const string FailedError = "The report could not be completed.";
        public const string CancelledError = "The report was cancelled before it finished.";

        public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(2);
        public static readonly TimeSpan CancelPollInterval = TimeSpan.FromSeconds(3);
        public static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(30);

        private readonly IReadOnlyList<IFirstResponderCheckSource> checkSources =
            sources ?? FirstResponderCatalogue.Sources;

        public async Task<FirstResponderRunSummary?> RunNextAsync(string claimedBy, CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString ?? throw new InvalidOperationException("No connection string was given."), log);

            var instances = new FirstResponderInstanceRepository(dbContext);

            await instances
                .UpdateStaleToFailedAsync(PlatformHoldStale.Cutoff(DateTime.UtcNow, StaleAfter), StaleError, token)
                .ConfigureAwait(false);

            var claimed = await new GetNextFirstResponderInstanceQuery(dbContext, claimedBy).ExecuteAsync(token)
                .ConfigureAwait(false);

            if (claimed is null)
            {
                return null;
            }

            var instance = await instances.GetByIdAsync(claimed.Id, token).ConfigureAwait(false);

            if (instance is null)
            {
                return null;
            }

            return await CompleteAsync(dbContext, instances, instance, false, token).ConfigureAwait(false);
        }

        public async Task<FirstResponderRunSummary?> RunInstanceAsync(DbContext dbContext, long id, string claimedBy,
            CancellationToken token = default)
        {
            var instances = new FirstResponderInstanceRepository(dbContext);

            if (await instances.UpdatePendingToRunningAsync(id, claimedBy, token).ConfigureAwait(false) == 0)
            {
                return null;
            }

            var instance = await instances.GetByIdAsync(id, token).ConfigureAwait(false);

            if (instance is null)
            {
                return null;
            }

            return await CompleteAsync(dbContext, instances, instance, true, token).ConfigureAwait(false);
        }

        private async Task<FirstResponderRunSummary> CompleteAsync(DbContext dbContext,
            FirstResponderInstanceRepository instances, FirstResponderInstance instance, bool failWhenCancelled,
            CancellationToken token)
        {
            await using var heartbeat = connectionString is null
                ? null
                : new CancellableJobHeartbeat(log, "FirstResponderJob", CancelPollInterval, token,
                    async stop =>
                    {
                        await using var own = DataConnectionDbContext.GetResilientDbContextDataConnection(
                            connectionString!, log);

                        await new FirstResponderInstanceRepository(own).UpdateHeartbeatOnlyAsync(instance.Id, stop)
                            .ConfigureAwait(false);
                    },
                    async stop =>
                    {
                        await using var own = DataConnectionDbContext.GetResilientDbContextDataConnection(
                            connectionString!, log);

                        return await new FirstResponderInstanceRepository(own).IsCancelRequestedAsync(instance.Id, stop)
                            .ConfigureAwait(false);
                    });

            var runToken = heartbeat?.Token ?? token;

            try
            {
                var summary = await RunAsync(dbContext, instances, instance, runToken).ConfigureAwait(false);

                await instances.UpdateCompletedAsync(instance.Id, FirstResponderInstanceStatus.Succeeded,
                    summary.ChecksEvaluated, summary.AlertCount, summary.NoteCount, summary.NewAlertCount,
                    summary.SourcesFailed, summary.ResultsDropped, null, token).ConfigureAwait(false);

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"FirstResponderJob: instance {instance.Guid} evaluated {summary.ChecksEvaluated} check(s), {summary.AlertCount} alert(s) of which {summary.NewAlertCount} new, {summary.NoteCount} note(s), {summary.SourcesFailed} source(s) failed.");
                }

                return summary;
            }
            catch (OperationCanceledException) when (heartbeat is { CancelRequested: true } &&
                                                     !token.IsCancellationRequested)
            {
                await instances.UpdateCompletedAsync(instance.Id, FirstResponderInstanceStatus.Cancelled, 0, 0, 0, 0, 0,
                    0, null, CancellationToken.None).ConfigureAwait(false);

                if (log.IsInfoEnabled)
                {
                    log.Info($"FirstResponderJob: instance {instance.Guid} was cancelled.");
                }

                return new FirstResponderRunSummary(instance.Id, 0, 0, 0, 0, 0, 0);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                if (failWhenCancelled)
                {
                    await instances.UpdateCompletedAsync(instance.Id, FirstResponderInstanceStatus.Failed, 0, 0, 0, 0,
                        0,
                        0, CancelledError, CancellationToken.None).ConfigureAwait(false);
                }

                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"FirstResponderJob: instance {instance.Guid} failed.", ex);

                await instances.UpdateCompletedAsync(instance.Id, FirstResponderInstanceStatus.Failed, 0, 0, 0, 0, 0, 0,
                    FailedError, CancellationToken.None).ConfigureAwait(false);

                return new FirstResponderRunSummary(instance.Id, 0, 0, 0, 0, 0, 0);
            }
        }

        private async Task<FirstResponderRunSummary> RunAsync(DbContext dbContext,
            FirstResponderInstanceRepository instances, FirstResponderInstance instance, CancellationToken token)
        {
            var window = new FirstResponderWindow(instance.WindowFromDate, instance.WindowToDate);
            var contrastWindow = new FirstResponderWindow(instance.ContrastFromDate, instance.ContrastToDate);
            var results = new FirstResponderResultRepository(dbContext);

            var evaluated = 0;
            var alerts = 0;
            var notes = 0;
            var fresh = 0;
            var failed = 0;
            var dropped = 0;
            var written = 0;
            var completed = 0;

            var evaluator = new FirstResponderSourceEvaluator(log);
            var thresholds = await FirstResponderThresholdLoader.LoadAsync(dbContext, log, token).ConfigureAwait(false)
                             ?? FirstResponderThresholdSet.Empty;

            await instances.UpdateThresholdHashAsync(instance.Id, thresholds.Hash, token).ConfigureAwait(false);

            foreach (var source in checkSources)
            {
                token.ThrowIfCancellationRequested();

                var outcome = await evaluator.EvaluateAsync(source, dbContext, window, thresholds, SourceTimeout,
                    $"instance {instance.Guid}", token).ConfigureAwait(false);

                if (outcome.Failed)
                {
                    failed++;
                }

                var contrast = await ContrastAsync(dbContext, source, contrastWindow, instance, token)
                    .ConfigureAwait(false);

                var matches = new List<FirstResponderResult>();

                foreach (var (check, observation, threshold, matched) in outcome.Evaluations)
                {
                    evaluated++;

                    if (!matched)
                    {
                        continue;
                    }

                    double? contrastValue = contrast.TryGetValue(
                        (observation.CheckKey, observation.Subject ?? string.Empty),
                        out var before)
                        ? before
                        : null;

                    bool? contrastMatched = contrastValue is null
                        ? null
                        : FirstResponderEvaluator.Matches(check.Comparison, contrastValue.Value, threshold.Value);

                    if (check.Severity == FirstResponderSeverity.Alert)
                    {
                        alerts++;

                        if (contrastMatched != true)
                        {
                            fresh++;
                        }
                    }
                    else
                    {
                        notes++;
                    }

                    if (written + matches.Count >= maximumResults)
                    {
                        dropped++;

                        continue;
                    }

                    matches.Add(new FirstResponderResult
                    {
                        FirstResponderInstanceId = instance.Id,
                        CheckKey = check.Key,
                        FamilyId = (short)check.Family,
                        SeverityId = (short)check.Severity,
                        Subject = Clip(observation.Subject, 500),
                        Value = observation.Value,
                        Threshold = threshold.Value,
                        ComparisonId = (short)check.Comparison,
                        ThresholdSourceId = (short)threshold.Source,
                        Unit = check.Unit,
                        SampleCount = observation.SampleCount,
                        BaselineMean = observation.BaselineMean,
                        BaselineStandardDeviation = observation.BaselineStandardDeviation,
                        ContrastValue = contrastValue,
                        ContrastMatched = contrastMatched is null ? null : (short)(contrastMatched.Value ? 1 : 0),
                        CreatedDate = DateTime.UtcNow
                    });
                }

                if (matches.Count > 0)
                {
                    await results.BulkCopyAsync(matches, token).ConfigureAwait(false);

                    written += matches.Count;
                }

                completed++;

                await instances.UpdateHeartbeatAsync(instance.Id, completed / (double)checkSources.Count, token)
                    .ConfigureAwait(false);
            }

            return new FirstResponderRunSummary(instance.Id, evaluated, alerts, notes, fresh, failed, dropped);
        }

        private async Task<Dictionary<(string CheckKey, string Subject), double>> ContrastAsync(DbContext dbContext,
            IFirstResponderCheckSource source, FirstResponderWindow contrastWindow, FirstResponderInstance instance,
            CancellationToken token)
        {
            var values = new Dictionary<(string CheckKey, string Subject), double>();

            try
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(SourceTimeout);

                var observations = await source.ObserveAsync(dbContext, contrastWindow, limit.Token)
                    .ConfigureAwait(false);

                foreach (var observation in observations)
                {
                    values[(observation.CheckKey, observation.Subject ?? string.Empty)] = observation.Value;
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error(
                    $"FirstResponderJob: the {source.Name} checks of instance {instance.Guid} could not be read for the contrast window, so its results carry no contrast.",
                    ex);
            }

            return values;
        }

        private static string? Clip(string? text, int length)
        {
            return text is null || text.Length <= length ? text : text[..length];
        }
    }
}