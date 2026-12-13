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
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App;
using Jube.App.Code;
using Jube.App.Code.Waf;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Security.PenTest;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jube.Test.App
{
    [Trait("Category", "Unit")]
    public sealed class BackgroundJobStartListTests
    {
        private static TaskCoordinator Coordinator()
        {
            return new TaskCoordinator(new CancellationTokenProvider());
        }

        private static ServiceProvider ProviderWithoutAnyJob()
        {
            return new ServiceCollection()
                .AddSingleton(Coordinator())
                .AddSingleton<IHostApplicationLifetime>(
                    new ApplicationLifetime(NullLogger<ApplicationLifetime>.Instance))
                .BuildServiceProvider();
        }

        [Fact]
        public async Task AnEntryThatCannotBeStartedLeavesTheEntriesAfterItToStartAsync()
        {
            var coordinator = Coordinator();
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>());
            var log = new TestLog();
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var failing = Startup.BackgroundJob(coordinator, environment, log, null, "ZzStartList:Failing",
                _ => Task.CompletedTask, CancellationToken.None,
                () => throw new InvalidOperationException("probe"));
            var following = Startup.BackgroundJob(coordinator, environment, log, null, "ZzStartList:Following",
                _ =>
                {
                    started.SetResult();

                    return Task.CompletedTask;
                }, CancellationToken.None);

            failing();
            following();

            await started.Task.WaitAsync(TimeSpan.FromSeconds(30));

            coordinator.BackgroundJobs.Find("ZzStartList:Failing").Should().BeNull();
            log.Entries.Should().ContainSingle(e => e.Level == "ERROR" && e.Message.Contains("ZzStartList:Failing"));
        }

        [Theory]
        [InlineData("False")]
        [InlineData("nonsense")]
        public void AnEntryThatIsSwitchedOffIsNeitherPreparedNorRegistered(string value)
        {
            var coordinator = Coordinator();
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string> { ["WafEnabled"] = value });
            var prepared = false;

            Startup.BackgroundJob(coordinator, environment, TestLog.NoOp, "WafEnabled", "ZzStartList:Off",
                _ => Task.CompletedTask, CancellationToken.None, () => prepared = true)();

            prepared.Should().BeFalse();
            coordinator.BackgroundJobs.All.Should().BeEmpty();
        }

        [Fact]
        public void AJobThatCannotBeResolvedFailsTheStartRatherThanBeingSkipped()
        {
            using var services = ProviderWithoutAnyJob();
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>());

            FluentActions.Invoking(() =>
                    // ReSharper disable once AccessToDisposedClosure
                    Startup.ComposeJobsStartedBeforeListening(services, environment, TestLog.NoOp))
                .Should().Throw<InvalidOperationException>().WithMessage($"*{nameof(ClientAssetPublisher)}*");
            // ReSharper disable once AccessToDisposedClosure
            FluentActions.Invoking(() => Startup.ComposeJobsStartedOnceListening(services, environment, TestLog.NoOp))
                .Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void TheJobsAreResolvedWhereAFailureStopsTheStart()
        {
            var program = File.ReadAllText(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App", "Program.cs"));
            var startup = File.ReadAllText(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App", "Startup.cs"));
            var configure = startup[startup.IndexOf("public void Configure(", StringComparison.Ordinal)..];
            var guarded = configure.IndexOf("try", StringComparison.Ordinal);

            program.IndexOf("Startup.StartJobsNeededBeforeListening(host.Services);", StringComparison.Ordinal)
                .Should().BePositive().And.BeLessThan(program.IndexOf("await host.StartAsync()",
                    StringComparison.Ordinal), "these jobs are under way before the server listens");
            configure.IndexOf("ComposeJobsStartedOnceListening(", StringComparison.Ordinal)
                .Should().BePositive().And.BeLessThan(guarded);
        }

        [Fact]
        public void TheServerListensOnlyAfterTheWaitForTheIpIntelligenceIndex()
        {
            var program = File.ReadAllText(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App", "Program.cs"));

            var jobs = program.IndexOf("Startup.StartJobsNeededBeforeListening(host.Services);",
                StringComparison.Ordinal);
            var wait = program.IndexOf(".WaitForIndexAsync(lifetime.ApplicationStopping)", StringComparison.Ordinal);
            var listen = program.IndexOf("await host.StartAsync()", StringComparison.Ordinal);

            program.IndexOf("PosixSignalRegistration.Create(PosixSignal.SIGTERM", StringComparison.Ordinal)
                .Should().BePositive().And.BeLessThan(wait, "a stop during the wait must be heard");
            wait.Should().BeGreaterThan(jobs).And.BeLessThan(listen);
        }

        [Theory]
        [InlineData("0", false)]
        [InlineData("-1", false)]
        [InlineData("nonsense", false)]
        [InlineData("10", true)]
        public void TheRevokedSessionSweepRunsOnlyWithAPositiveInterval(string value, bool expected)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["RevokedSessionCheckIntervalValue"] = value });

            new RevokedSessionSweeper(environment, TestLog.NoOp, [], new Jube.BackgroundJobs.BackgroundJobRegistry())
                .Prepare().Should().Be(expected);
        }

        [Fact]
        public async Task ARegistryRefreshThatFailsOnTheFirstLoadIsTriedAgainAsync()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = "not a connection string",
                ["WafRefreshInterval"] = "s",
                ["WafRefreshIntervalValue"] = "1"
            });
            var registry = new Jube.BackgroundJobs.BackgroundJobRegistry();
            using var stop = new CancellationTokenSource();

            var running = new WafRegistryRefreshService(environment, TestLog.NoOp, new WafRegistry(), registry)
                .StartAsync(stop.Token);
            var job = registry.Register("WafRegistryRefresh:Refresh");
            var deadline = DateTime.UtcNow.AddSeconds(30);
            long failures = 0;

            while (failures < 2 && DateTime.UtcNow < deadline && !running.IsCompleted)
            {
                await Task.Delay(500, CancellationToken.None);
                failures += job.Sample().Failures;
            }

            await stop.CancelAsync();
            await running.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.None,
                TaskScheduler.Default);

            failures.Should().BeGreaterThanOrEqualTo(2);
        }
    }
}
