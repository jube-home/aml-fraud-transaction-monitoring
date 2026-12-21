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

using System.Globalization;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.DynamicEnvironment;
using Jube.Service.Query.Graph.Jobs;
using Jube.Service.Query.Graph.Resolution;
using Jube.Service.Query.Graph.Resolution.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.Helpers;
using log4net;

namespace Jube.Service.Query.Graph
{
    public sealed class GraphJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs,
        Jube.Engine.Engine? engine = null)
    {
        private readonly GraphFirstBuildGate firstBuild = new();

        public Task StartArchiveKeyIndexAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:ArchiveKeyIndex"), "WaitGraphArchiveKeyIndex", 3600000,
                10, ArchiveKeyIndexAsync, token);
        }

        public Task StartBuildAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:Build"), "WaitGraphBuild", 60000,
                20, BuildAsync, token);
        }

        public async Task StartBuildQueueAsync(CancellationToken token)
        {
            if (engine == null)
            {
                await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);

                return;
            }

            var job = backgroundJobs.Register("GraphJobs:BuildQueue");

            while (engine.Context.ConcurrentQueues.PendingGraphBuilds == null)
            {
                await Task.Delay(100, token).ConfigureAwait(false);
            }

            var work = new GraphBuildQueueWork(NewBuildJob, new RespMessageQueueDeadLetterWriter(dynamicEnvironment,
                () => engine.Context.Tasks.EntityAnalysisModelManager?.Context.EntityAnalysisModels.QueueOwners ?? [],
                log, engine.Context.Services.RespMessageQueueConnection));

            await RespMessageQueueJobRelay.RunAsync(engine.Context.ConcurrentQueues.PendingGraphBuilds, 1, job,
                work.ProcessAsync, dynamicEnvironment, "GraphJobs:BuildQueue", log, token).ConfigureAwait(false);
        }

        public Task StartHubsAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:Hubs"), "WaitGraphHubs", 3600000,
                60, HubsAsync, token,
                "True".Equals(dynamicEnvironment.AppSettings("EnableGraphBuild"), StringComparison.OrdinalIgnoreCase)
                    ? WaitForFirstBuildAsync
                    : null);
        }

        public Task StartCommunitiesAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:Communities"), "WaitGraphCommunities", 60000,
                90, CommunitiesAsync, token);
        }

        public Task StartDistanceAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:Distance"), "WaitGraphDistance", 60000,
                120, DistanceAsync, token);
        }

        public Task StartPatternsAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:Patterns"), "WaitGraphPatterns", 60000,
                150, PatternsAsync, token);
        }

        public Task StartEntityResolutionAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:EntityResolution"), "WaitGraphEntityResolution", 3600000,
                180, EntityResolutionAsync, token);
        }

        public Task StartRetentionAsync(CancellationToken token)
        {
            return RunAsync(backgroundJobs.Register("GraphJobs:Retention"), "WaitGraphRetention", 86400000,
                15, RetentionAsync, token);
        }

        private Task RunAsync(BackgroundJob job, string waitSetting, long defaultWaitMilliseconds, int delaySeconds,
            Func<BackgroundJobRun, CancellationToken, Task> cycle, CancellationToken token,
            Func<CancellationToken, Task>? beforeFirstCycle = null)
        {
            var wait = TimeSpan.FromMilliseconds(DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                waitSetting, defaultWaitMilliseconds));

            return BackgroundJobLoop.RunAsync(job, TimeSpan.FromSeconds(delaySeconds), wait, cycle, log,
                beforeFirstCycle, token);
        }

        private async Task WaitForFirstBuildAsync(CancellationToken token)
        {
            var atMost = TimeSpan.FromMilliseconds(
                DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "WaitGraphHubs", 3600000));

            if (!await firstBuild.WaitAsync(atMost, token).ConfigureAwait(false) && log.IsWarnEnabled)
            {
                log.Warn("GraphJobs: no build cycle has completed since the start, so the hubs are worked out " +
                         "on the graph as it stands.");
            }
        }

        private async Task ArchiveKeyIndexAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphArchiveKeyIndexJob(dynamicEnvironment.AppSettings("ConnectionString"),
                dynamicEnvironment.AppSettings("MigrationConnectionString"), log,
                (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                    "GraphArchiveKeyIndexCommandTimeoutSeconds",
                    GraphArchiveKeyIndexJob.DefaultCommandTimeoutSeconds));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            run.Items(result.Created ? 1 : 0);

            if (result.Skipped != null)
            {
                run.Skipped();
            }

            if (log.IsInfoEnabled && (result.Created || result.Skipped != null))
            {
                log.Info($"GraphJobs: ArchiveKey index valid {result.Valid}, created {result.Created}, " +
                         $"skipped {result.Skipped ?? "none"}.");
            }
        }

        private async Task EntityResolutionAsync(BackgroundJobRun run, CancellationToken token)
        {
            var keys = (dynamicEnvironment.AppSettings("GraphEntityMatchFuzzyKeys") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var job = new GraphEntityResolutionJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                new GraphEntityResolutionOptions(
                    int.Parse(dynamicEnvironment.AppSettings("GraphEntityMatchMaximumCluster"),
                        CultureInfo.InvariantCulture),
                    "True".Equals(dynamicEnvironment.AppSettings("GraphEntityMatchAutoConfirmHard"),
                        StringComparison.OrdinalIgnoreCase),
                    keys,
                    double.Parse(dynamicEnvironment.AppSettings("GraphEntityMatchMinimumPosterior"),
                        CultureInfo.InvariantCulture)));

            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            run.Items(result.HardCandidates + result.FuzzyCandidates);

            if (log.IsInfoEnabled && (result.HardCandidates > 0 || result.FuzzyCandidates > 0))
            {
                log.Info(
                    $"GraphJobs: entity resolution hard {result.HardCandidates}, fuzzy {result.FuzzyCandidates}, " +
                    $"auto-confirmed {result.AutoConfirmed}, resolved nodes {result.ResolvedNodes}.");
            }
        }

        private async Task BuildAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphBuildJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                (int)Setting("GraphBuildBatchSize"), (int)Setting("GraphBuildMaximumBatchesPerCycle"),
                (int)Setting("GraphRetentionDays"),
                double.Parse(dynamicEnvironment.AppSettings("GraphReferenceAmount"), CultureInfo.InvariantCulture),
                "True".Equals(dynamicEnvironment.AppSettings("GraphBuildRequiresArchiveKeyIndex"),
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

            if (log.IsInfoEnabled && (result.Batches > 0 || result.Retracted > 0 || result.Skipped != null))
            {
                log.Info($"GraphJobs: build tenants {result.Tenants}, definitions {result.Definitions}, " +
                         $"batches {result.Batches}, events {result.Events}, retracted {result.Retracted}, " +
                         $"skipped {result.Skipped ?? "none"}.");
            }
        }

        private GraphBuildJob NewBuildJob()
        {
            return new GraphBuildJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                (int)Setting("GraphBuildBatchSize"), (int)Setting("GraphBuildMaximumBatchesPerCycle"),
                (int)Setting("GraphRetentionDays"),
                double.Parse(dynamicEnvironment.AppSettings("GraphReferenceAmount"), CultureInfo.InvariantCulture),
                "True".Equals(dynamicEnvironment.AppSettings("GraphBuildRequiresArchiveKeyIndex"),
                    StringComparison.OrdinalIgnoreCase));
        }

        private async Task HubsAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphHubJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                double.Parse(dynamicEnvironment.AppSettings("GraphHubPercentile"), CultureInfo.InvariantCulture),
                (int)Setting("GraphHubMinimumDegree"));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Hubs);

            if (log.IsInfoEnabled)
            {
                log.Info($"GraphJobs: hubs tenants {result.Tenants}, hubs {result.Hubs}, " +
                         $"edges reweighted {result.EdgesReweighted}.");
            }
        }

        private async Task CommunitiesAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphCommunityJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                double.Parse(dynamicEnvironment.AppSettings("GraphCommunityResolution"), CultureInfo.InvariantCulture),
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

            if (log.IsInfoEnabled)
            {
                log.Info($"GraphJobs: communities tenants {result.Tenants}, nodes {result.Nodes}, " +
                         $"communities {result.Communities}, skipped {result.Skipped ?? "none"}.");
            }
        }

        private async Task DistanceAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphDistanceJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                (int)Setting("GraphDistanceCap"), (int)Setting("GraphAlgorithmsMaximumEdges"));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Nodes);

            if (log.IsInfoEnabled)
            {
                log.Info($"GraphJobs: distance tenants {result.Tenants}, seeds {result.Seeds}, nodes {result.Nodes}.");
            }
        }

        private async Task PatternsAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphPatternJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                (int)Setting("GraphPatternWindowDays"), (int)Setting("GraphPatternMaximumEvents"),
                double.Parse(dynamicEnvironment.AppSettings("GraphPatternStructuringThreshold"),
                    CultureInfo.InvariantCulture));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }

            run.Items(result.Patterns);

            if (log.IsInfoEnabled && result.Patterns > 0)
            {
                log.Info($"GraphJobs: patterns tenants {result.Tenants}, events {result.Events}, " +
                         $"patterns {result.Patterns}.");
            }
        }

        private async Task RetentionAsync(BackgroundJobRun run, CancellationToken token)
        {
            var job = new GraphRetentionJob(dynamicEnvironment.AppSettings("ConnectionString"),
                dynamicEnvironment.AppSettings("MigrationConnectionString"), log, (int)Setting("GraphRetentionDays"));
            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            if (result.Failure != null)
            {
                run.Failed(result.Failure);
            }
        }

        private long Setting(string name)
        {
            return long.Parse(dynamicEnvironment.AppSettings(name), NumberStyles.Integer,
                CultureInfo.InvariantCulture);
        }
    }
}