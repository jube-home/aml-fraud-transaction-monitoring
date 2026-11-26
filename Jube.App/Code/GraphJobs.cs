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

using Jube.BackgroundJobs.Interfaces;

using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Jube.Service.Query.Graph.Jobs;
using Jube.Service.Query.Graph.Resolution;
using Jube.Service.Query.Graph.Resolution.Models;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code
{
    public sealed class GraphJobs(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, IBackgroundJobRegistry backgroundJobs)
        : HostedJobService(dynamicEnvironment, log, "GraphJobs", backgroundJobs)
    {
        private readonly GraphFirstBuildGate firstBuild = new();

        protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.WhenAll(
            RunAsync("ArchiveKeyIndex", "EnableGraphArchiveKeyIndex", "WaitGraphArchiveKeyIndex", 3600000, ArchiveKeyIndexAsync,
                stoppingToken, TimeSpan.FromSeconds(10)),
            RunAsync("Build", "EnableGraphBuild", "WaitGraphBuild", 60000, BuildAsync, stoppingToken,
                TimeSpan.FromSeconds(20)),
            RunAsync("BuildQueue", "EnableGraphBuild", "WaitGraphBuildQueue", 1000, BuildQueueAsync, stoppingToken,
                TimeSpan.FromSeconds(25)),
            RunAsync("Hubs", "EnableGraphHubs", "WaitGraphHubs", 3600000, HubsAsync, stoppingToken, TimeSpan.FromSeconds(60),
                "True".Equals(JobEnvironment.AppSettings("EnableGraphBuild"), StringComparison.OrdinalIgnoreCase)
                    ? WaitForFirstBuildAsync
                    : null),
            RunAsync("Communities", "EnableGraphCommunities", "WaitGraphCommunities", 60000, CommunitiesAsync, stoppingToken,
                TimeSpan.FromSeconds(90)),
            RunAsync("Distance", "EnableGraphDistance", "WaitGraphDistance", 60000, DistanceAsync, stoppingToken,
                TimeSpan.FromSeconds(120)),
            RunAsync("Patterns", "EnableGraphPatterns", "WaitGraphPatterns", 60000, PatternsAsync, stoppingToken,
                TimeSpan.FromSeconds(150)),
            RunAsync("EntityResolution", "EnableGraphEntityResolution", "WaitGraphEntityResolution", 3600000,
                EntityResolutionAsync, stoppingToken, TimeSpan.FromSeconds(180)),
            RunAsync("Retention", "EnableGraphRetention", "WaitGraphRetention", 86400000, RetentionAsync, stoppingToken,
                TimeSpan.FromSeconds(15)));

        private async Task WaitForFirstBuildAsync(CancellationToken token)
        {
            var atMost = TimeSpan.FromMilliseconds(
                HostedServiceSettings.Number(JobEnvironment, JobLog, "WaitGraphHubs", 3600000));

            if (!await firstBuild.WaitAsync(atMost, token).ConfigureAwait(false) && JobLog.IsWarnEnabled)
            {
                JobLog.Warn("GraphJobs: no build cycle has completed since the start, so the hubs are worked out " +
                            "on the graph as it stands.");
            }
        }

        private async Task ArchiveKeyIndexAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphArchiveKeyIndexJob(JobEnvironment.AppSettings("ConnectionString"),
                JobEnvironment.AppSettings("MigrationConnectionString"), JobLog,
                (int)HostedServiceSettings.Number(JobEnvironment, JobLog, "GraphArchiveKeyIndexCommandTimeoutSeconds",
                    GraphArchiveKeyIndexJob.DefaultCommandTimeoutSeconds));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            run.Items(result.Created ? 1 : 0);

            if (result.Skipped != null)
            {
                run.Skipped();
            }

            if (JobLog.IsInfoEnabled && (result.Created || result.Skipped != null))
            {
                JobLog.Info($"GraphJobs: ArchiveKey index valid {result.Valid}, created {result.Created}, " +
                         $"skipped {result.Skipped ?? "none"}.");
            }
        }

        private async Task EntityResolutionAsync(BackgroundJobRun run, CancellationToken token)
        {
            var keys = (JobEnvironment.AppSettings("GraphEntityMatchFuzzyKeys") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var job = new GraphEntityResolutionJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                new GraphEntityResolutionOptions(
                    int.Parse(JobEnvironment.AppSettings("GraphEntityMatchMaximumCluster"),
                        CultureInfo.InvariantCulture),
                    "True".Equals(JobEnvironment.AppSettings("GraphEntityMatchAutoConfirmHard"),
                        StringComparison.OrdinalIgnoreCase),
                    keys,
                    double.Parse(JobEnvironment.AppSettings("GraphEntityMatchMinimumPosterior"),
                        CultureInfo.InvariantCulture)));

            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            run.Items(result.HardCandidates + result.FuzzyCandidates);

            if (JobLog.IsInfoEnabled && (result.HardCandidates > 0 || result.FuzzyCandidates > 0))
            {
                JobLog.Info($"GraphJobs: entity resolution hard {result.HardCandidates}, fuzzy {result.FuzzyCandidates}, " +
                         $"auto-confirmed {result.AutoConfirmed}, resolved nodes {result.ResolvedNodes}.");
            }
        }

        private async Task BuildAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphBuildJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                (int)Setting("GraphBuildBatchSize"), (int)Setting("GraphBuildMaximumBatchesPerCycle"),
                (int)Setting("GraphRetentionDays"),
                double.Parse(JobEnvironment.AppSettings("GraphReferenceAmount"), CultureInfo.InvariantCulture),
                "True".Equals(JobEnvironment.AppSettings("GraphBuildRequiresArchiveKeyIndex"),
                    StringComparison.OrdinalIgnoreCase));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            firstBuild.Observe(result);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Events);

            if (result.Skipped != null)
            {
                run.Skipped();
            }

            if (JobLog.IsInfoEnabled && (result.Batches > 0 || result.Retracted > 0 || result.Skipped != null))
            {
                JobLog.Info($"GraphJobs: build tenants {result.Tenants}, definitions {result.Definitions}, " +
                         $"batches {result.Batches}, events {result.Events}, retracted {result.Retracted}, " +
                         $"skipped {result.Skipped ?? "none"}.");
            }
        }

        private async Task BuildQueueAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphBuildJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                (int)Setting("GraphBuildBatchSize"), (int)Setting("GraphBuildMaximumBatchesPerCycle"),
                (int)Setting("GraphRetentionDays"),
                double.Parse(JobEnvironment.AppSettings("GraphReferenceAmount"), CultureInfo.InvariantCulture),
                "True".Equals(JobEnvironment.AppSettings("GraphBuildRequiresArchiveKeyIndex"),
                    StringComparison.OrdinalIgnoreCase));
            var result = await job.ApplyQueuedAsync((int)Setting("GraphBuildQueueBatchSize"), token).ConfigureAwait(false);

            run.Items(result.Entries);

            if (result.Entries == 0)
            {
                run.Skipped();
            }

            if (JobLog.IsDebugEnabled && result.Entries > 0)
            {
                JobLog.Debug($"GraphJobs: queue entries {result.Entries}, tenants {result.Tenants}, events {result.Events}, " +
                          $"dropped {result.Dropped}.");
            }
        }

        private async Task HubsAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphHubJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                double.Parse(JobEnvironment.AppSettings("GraphHubPercentile"), CultureInfo.InvariantCulture),
                (int)Setting("GraphHubMinimumDegree"));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Hubs);

            if (JobLog.IsInfoEnabled)
            {
                JobLog.Info($"GraphJobs: hubs tenants {result.Tenants}, hubs {result.Hubs}, " +
                         $"edges reweighted {result.EdgesReweighted}.");
            }
        }

        private async Task CommunitiesAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphCommunityJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                double.Parse(JobEnvironment.AppSettings("GraphCommunityResolution"), CultureInfo.InvariantCulture),
                (int)Setting("GraphAlgorithmsMaximumEdges"));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Communities);

            if (result.Skipped != null)
            {
                run.Skipped();
            }

            if (JobLog.IsInfoEnabled)
            {
                JobLog.Info($"GraphJobs: communities tenants {result.Tenants}, nodes {result.Nodes}, " +
                         $"communities {result.Communities}, skipped {result.Skipped ?? "none"}.");
            }
        }

        private async Task DistanceAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphDistanceJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                (int)Setting("GraphDistanceCap"), (int)Setting("GraphAlgorithmsMaximumEdges"));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Nodes);

            if (JobLog.IsInfoEnabled)
            {
                JobLog.Info($"GraphJobs: distance tenants {result.Tenants}, seeds {result.Seeds}, nodes {result.Nodes}.");
            }
        }

        private async Task PatternsAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphPatternJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                (int)Setting("GraphPatternWindowDays"), (int)Setting("GraphPatternMaximumEvents"),
                double.Parse(JobEnvironment.AppSettings("GraphPatternStructuringThreshold"),
                    CultureInfo.InvariantCulture));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Patterns);

            if (JobLog.IsInfoEnabled && result.Patterns > 0)
            {
                JobLog.Info($"GraphJobs: patterns tenants {result.Tenants}, events {result.Events}, " +
                         $"patterns {result.Patterns}.");
            }
        }

        private async Task RetentionAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphRetentionJob(JobEnvironment.AppSettings("ConnectionString"),
                JobEnvironment.AppSettings("MigrationConnectionString"), JobLog, (int)Setting("GraphRetentionDays"));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }
        }

        private long Setting(string name)
        {
            return long.Parse(JobEnvironment.AppSettings(name), NumberStyles.Integer,
                CultureInfo.InvariantCulture);
        }
    }
}
