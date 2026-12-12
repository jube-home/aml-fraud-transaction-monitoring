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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App;
using Jube.BackgroundJobs;
using Jube.Service.Query.RagCorpusSync;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagCorpusSyncJobsTests(DatabaseFixture fx)
    {
        private static Task RunToEndAsync(RagCorpusSyncScenario scenario, string directory, bool enabled,
            BackgroundJobRegistry registry, bool askJooby = true)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = scenario.ConnectionString,
                ["EnableRagCorpusSync"] = enabled ? "True" : "False",
                ["EnableAskJooby"] = askJooby ? "True" : "False",
                ["RagCorpusDirectory"] = directory,
                ["RagCorpusSyncPauseMilliseconds"] = "0",
                ["RagCorpusSyncProgressSeconds"] = "0"
            });

            var jobs = new RagCorpusSyncJobs(environment, scenario.Log, registry) { StartDelay = TimeSpan.Zero };
            var coordinator = new TaskCoordinator(new CancellationTokenProvider(), scenario.Log, registry);

            Startup.BackgroundJob(coordinator, environment, scenario.Log, "EnableRagCorpusSync",
                "RagCorpusSyncJobs:Sync", jobs.StartAsync, CancellationToken.None, jobs.Prepare)();

            return coordinator.WaitForAllAsync().WaitAsync(TimeSpan.FromSeconds(120));
        }

        [Fact]
        public async Task WithTheSwitchOffNothingIsReadAndNothingIsWrittenAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(1, 3, false);
            corpus.Write();
            var registry = new BackgroundJobRegistry();

            await RunToEndAsync(scenario, corpus.Directory, false, registry);

            (await scenario.RunsAsync()).Should().BeEmpty();
            (await scenario.ChunksAsync()).Should().BeEmpty();
            registry.All.Should().BeEmpty("a node with the switch off registers no job");
        }

        [Fact]
        public async Task WithAskJoobySwitchedOffNothingIsLockedReadOrWrittenAndOneLineSaysWhyAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(1, 3, false);
            corpus.Write();
            var registry = new BackgroundJobRegistry();

            await RunToEndAsync(scenario, corpus.Directory, true, registry, false);

            (await scenario.RunsAsync()).Should().BeEmpty();
            (await scenario.ChunksAsync()).Should().BeEmpty();
            registry.All.Should().BeEmpty();
            scenario.Log.Entries.Should()
                .ContainSingle(e => e.Level == "INFO" && e.Message.Contains("Ask Jooby is off"));
        }

        [Fact]
        public async Task WithTheSwitchOnTheSyncRunsOnceAtStartAndTheJobEndsAndIsVisibleToTheJobTelemetryAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(2, 5, false);
            corpus.Write();
            var registry = new BackgroundJobRegistry();

            await RunToEndAsync(scenario, corpus.Directory, true, registry);

            var job = registry.Find("RagCorpusSyncJobs:Sync").Should().NotBeNull().And.Subject.As<BackgroundJob>();
            var sample = job.Sample();

            job.OneShot.Should().BeTrue();
            sample.Alive.Should().BeFalse();
            sample.Runs.Should().Be(1);
            sample.Items.Should().Be(corpus.Chunks.Count);
            sample.Failures.Should().Be(0);
            sample.EndedUnexpectedly.Should().BeFalse();
            registry.All.Should().Contain(job);

            var run = (await scenario.RunsAsync()).Single();

            run.HostName.Should().Be(Environment.MachineName);
            RagCorpusSyncAssertions.LiveRowsEqualTheCorpus(await scenario.ChunksAsync(), corpus);
        }

        [Fact]
        public async Task ARestartOfTheNodeIsWhatTriggersTheNextCheckAndAnUnchangedCorpusIsSkippedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(2, 5, false);
            corpus.Write();

            await RunToEndAsync(scenario, corpus.Directory, true, new BackgroundJobRegistry());

            var restart = new BackgroundJobRegistry();

            await RunToEndAsync(scenario, corpus.Directory, true, restart);

            restart.Find("RagCorpusSyncJobs:Sync")!.Sample().Skipped.Should().Be(1);
            (await scenario.RunsAsync()).Should().ContainSingle();

            corpus.Remove(corpus.Chunks.Last());
            corpus.Write();

            await RunToEndAsync(scenario, corpus.Directory, true, new BackgroundJobRegistry());

            (await scenario.RunsAsync()).Should().HaveCount(2);
        }

        [Fact]
        public async Task AFailedSyncIsCountedAsAFailureOfTheJobTelemetryAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = new SyntheticRagCorpus();
            var registry = new BackgroundJobRegistry();

            await RunToEndAsync(scenario, System.IO.Path.Combine(corpus.Directory, "nowhere"), true, registry);

            var sample = registry.Find("RagCorpusSyncJobs:Sync")!.Sample();

            sample.Failures.Should().Be(1);
            sample.LastError.Should().NotBeNullOrEmpty();
            (await scenario.RunsAsync()).Single().FailureId.Should().Be(1);
        }
    }
}