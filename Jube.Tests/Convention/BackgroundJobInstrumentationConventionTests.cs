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
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.BackgroundJobs;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class BackgroundJobInstrumentationConventionTests
    {
        private const string HowToInstrument =
            "How to instrument a background job (three steps): "
            + "1) var job = backgroundJobs.Register(\"Name\") on the injected IBackgroundJobRegistry (pass oneShot: true for a job meant to finish, or a "
            + "longer runningWarnAfter for a job that legitimately runs long); "
            + "2) around each cycle or item, using var run = job.Start(); then run.Items(n), run.Skipped() and "
            + "run.Failed(ex) wherever an exception is caught and swallowed; "
            + "3) when the loop or service ends, job.Ended(ex); a periodic job is instead a plain class that calls "
            + "BackgroundJobLoop.RunAsync from a Start method and is listed in one of the ComposeJobs lists in Startup, where "
            + "the task coordinator records that it is alive. "
            + "Only if a job genuinely cannot be instrumented, add it to the allow-list in this test with a reason.";

        private const string LoopCall = "BackgroundJobLoop.RunAsync(";
        private const string HeldLoopCall = "BackgroundJobLoop.RunThroughPlatformHoldAsync(";

        private static readonly HashSet<string> plainJobsWithoutALoop = new(StringComparer.Ordinal)
        {
            "CaseNarrativeRefreshJobs", "ClientAssetPublisher", "RoutingExemplarWarmupJobs", "SvirfdStartup"
        };

        // ReSharper disable once CollectionNeverUpdated.Local
        private static readonly Dictionary<string, string> taskStarterAllowList = new(StringComparer.Ordinal);

        private static readonly Dictionary<string, (int Count, string Reason)> fireAndForgetAllowList =
            new(StringComparer.Ordinal)
            {
                ["Jube.App/Code/ClientAssetCompressor.cs"] =
                    (2, "Awaited CPU offload of two compressions inside one method; the caller observes the result."),
                ["Jube.App/Code/ShutdownSequence.cs"] =
                    (3,
                        "The phases of shutdown, each awaited against a budget; whatever does not finish is logged by name before the process exits."),
                ["Jube.App/Code/RespConnectionStringChangeReaction.cs"] =
                    (1,
                        "A one-off reaction to a settings change: the task is kept in Pending, every failure and the final give-up are logged, and the loop ends on its own after a bounded number of attempts."),
                ["Jube.App/Middlewares/HybridAuthorisationHandler.cs"] =
                    (1, "Awaited CPU offload inside a request; the caller observes the result."),
                ["Jube.Cache/CacheService.cs"] =
                    (1,
                        "Awaited offload of the blocking connect inside ReconnectAsync; the caller observes the result."),
                ["Jube.App/Startup.cs"] =
                    (1, "Instrumented: job Startup:WireSchemaWarmup, one shot."),
                ["Jube.Cache/Resp/CachePayloadRepository.cs"] =
                    (2,
                        "Instrumented: the local cache timer (new Timer, then Task.Run) records job LocalCacheInstanceTimer."),
                ["Jube.Engine/AdvancedAnalytics/Training/AdvancedAnalyticsDedicatedThread.cs"] =
                    (1,
                        "A dedicated thread for one training computation; it returns a Task that the training run awaits."),
                ["Jube.Engine/AdvancedAnalytics/Training/AdvancedAnalyticsTrainingWorker.cs"] =
                    (1, "Instrumented: job AdvancedAnalyticsTrainingRun, one run per launched training run."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/AmqpTaskStarter.cs"] =
                    (1, "Shutdown teardown of the RabbitMQ consumer; runs once, catches and logs at Error."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/NotificationsViaAmqpStarter.cs"] =
                    (1, "Instrumented: job NotificationsViaAmqpTask, one run per message."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/ProcessesViaAmqpStarter.cs"] =
                    (1, "Instrumented: job ProcessesViaAmqpTask, one run per message."),
                ["Jube.Engine/EntityAnalysisModelInvoke/Simulation/InlineScriptRunner.cs"] =
                    (1,
                        "Awaited, with a timeout, to run a user script off the caller; the caller observes the result."),
                ["Jube.Engine/EntityAnalysisModelInvoke/Response/ResponseScriptRunner.cs"] =
                    (1,
                        "Awaited, with a timeout, to run a user script off the caller; the caller observes the result."),
                ["Jube.Engine/EntityAnalysisModelManager/BackgroundTasks/TaskStarters/BacktestHeartbeat.cs"] =
                    (1, "Instrumented: job EntityBacktestHeartbeat, one run per heartbeat."),
                ["Jube.Engine/Exhaustive/Stages/AnomalyDetectionStage.cs"] =
                    (1, "Awaited CPU offload of one anomaly run; the caller observes the result."),
                ["Jube.Engine/InboundQueue/AmqpInboundConsumer.cs"] =
                    (1, "Instrumented: job AmqpTask, one run per message handled."),
                ["Jube.Monitoring/Program.cs"] =
                    (1,
                        "Separate process with no way to flush job counters; the sampling loop logs each failed cycle to the error stream."),
                ["Jube.Parser/Compiler/RuleSandbox.cs"] =
                    (1, "Awaited, with a timeout, to run a rule off the caller; the caller observes the result."),
                ["Jube.Service/Agent/AdvancedAnalyticsTools/DistributionsAndHistograms/FitScoring.cs"] =
                    (1, "Awaited CPU offload with a timeout; the caller observes the result."),
                ["Jube.Service/AskJoobyConversation/AskJoobyConversationService.cs"] =
                    (2,
                        "One is instrumented (job AskJoobyCompaction, one shot); the other is a stream pump that is awaited and reports errors through its channel."),
                ["Jube.Service/AskJoobyConversation/Pdf/AskJoobyPdfExtractionGate.cs"] =
                    (1,
                        "Awaited CPU offload of one extraction under a deadline; the caller observes the result and an abandoned extraction releases its slot when it ends."),
                ["Jube.Svirfd/Library/Feed/SnapshotReader.cs"] =
                    (1, "Awaited CPU offload of one snapshot decode; the caller observes the result."),
                ["Jube.Svirfd/Library/Store/IndexStore.cs"] =
                    (1,
                        "Vendored library: one rebuild of the in memory address type model at a time; on failure the old model stays served and the next delta tries again."),
                ["Jube.Svirfd/Library/SvirfdClient.cs"] =
                    (8,
                        "Vendored library: the start, follow and stream loops of the IP intelligence index log their failures and report state, staleness and next retry through the IP lookup status."),
                ["Jube.Service/AskJoobyTurnControl/AskJoobyTurnSupervisor.cs"] =
                    (1, "Instrumented: job AskJoobyTurnSupervisor, one worker per live turn."),
                ["Jube.Service/Query/RagCorpusSync/RagCorpusSyncJob.cs"] =
                    (3,
                        "Awaited CPU offload of the corpus digest, the corpus read and the chunk file read of a batch inside the instrumented job RagCorpusSyncJobs:Sync; the caller observes every result."),
                ["Jube.RespMessageQueue/RespMessageQueueConnection.cs"] =
                    (1,
                        "The heartbeat and orphan sweep timer of a plain library that references no background job registry; it logs each failure and runs again at the next interval."),
                ["Jube.Rag/Embedding/RagEmbeddingDelayTimeProvider.cs"] =
                    (1,
                        "The timer a test hands the embedding client so that its Polly waits run on an injected delay; a production client never creates one, and the wait it stands for is awaited by the retry."),
                ["Jube.Service/Query/RagCorpusSync/RagCorpusSyncRun.cs"] =
                    (1,
                        "The progress ticker of one run of the instrumented job RagCorpusSyncJobs:Sync; it ends with the run, is awaited when the run ends and logs its own failure."),
                ["Jube.Rag/Embedding/RagEmbeddingClient.cs"] =
                    (1,
                        "Awaited inside the embedding request loop run by the corpus embedding of the build (-p:RagEmbed=true), a separate process with no background job registry; the caller observes the result."),
                ["Jube.Service/Process/ProcessStepWorker.cs"] =
                    (1, "Instrumented: job ProcessWorker:LockExtender, one run per lock extension."),
                ["Jube.TaskCancellation/TaskCoordinator.cs"] =
                    (1, "The coordinator itself: it registers every task it runs as a background job."),
                ["Jube.TaskCancellation/TaskHelper/TaskHelper.cs"] =
                    (1, "Awaited helper that measures a task; the caller observes the result.")
            };

        private static readonly HashSet<string> excludedDirectories = new(StringComparer.Ordinal)
        {
            "bin", "obj", "node_modules", ".claude", ".git", ".idea", ".vs", "worktrees"
        };

        private static string Root => PenTestPaths.RepositoryRoot;

        private static IEnumerable<string> ProductionSources()
        {
            return Directory.EnumerateDirectories(Root, "Jube.*", SearchOption.TopDirectoryOnly)
                .Where(project => Path.GetFileName(project) is not ("Jube.Tests" or "Jube.LoadTest"))
                .SelectMany(Walk);
        }

        private static IEnumerable<string> Walk(string directory)
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*.cs"))
            {
                yield return file;
            }

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (excludedDirectories.Contains(Path.GetFileName(child)))
                {
                    continue;
                }

                foreach (var file in Walk(child))
                {
                    yield return file;
                }
            }
        }

        private static string Code(string path)
        {
            return string.Join('\n', File.ReadAllLines(path)
                .Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)
                            && !l.TrimStart().StartsWith('*')));
        }

        private static string Relative(string path)
        {
            return Path.GetRelativePath(Root, path).Replace('\\', '/');
        }

        private static string JobName(string expression)
        {
            if (expression.StartsWith('"'))
            {
                return expression.Trim('"');
            }

            var field = typeof(JobWakeNames).GetField(expression.Split('.')[1]);

            return (string)field!.GetRawConstantValue()!;
        }

        [Fact]
        public void EveryPlainBackgroundJobIsRegisteredAndStartedFromTheStartList()
        {
            var startup = Code(Path.Combine(Root, "Jube.App", "Startup.cs"));

            var entries = startListEntry.Matches(startup)
                .Select(m => (Type: m.Groups["type"].Value, Method: m.Groups["method"].Value,
                    Name: JobName(m.Groups["name"].Value), Token: m.Groups["token"].Value))
                .ToList();

            var registrations = startup + Code(Path.Combine(Root, "Jube.App", "Code", "ProcessEngine",
                "ProcessFeatureRegistration.cs"));

            var plain = ProductionSources()
                .Where(IsPlainBackgroundJob)
                .ToDictionary(p => Path.GetFileNameWithoutExtension(p), Code, StringComparer.Ordinal);

            plain.Should().NotBeEmpty("the product has plain background jobs and the scan must find them");

            startAllOnceStarted.IsMatch(startup)
                .Should().BeTrue(
                    "every job not needed before the server listens starts once the application has started");

            entries.Where(w => w.Token == "drained").Select(s => s.Name).Should().Equal(
                ["DynamicEnvironmentRefreshService:Refresh", "PlatformHoldMonitor:Poll", "WafAttackFlush:Flush"],
                "only a job that must keep working while requests drain, or whose last write must follow the last "
                + "request, outlives the stopping signal");

            ProductionSources()
                .Where(w => !Relative(w).StartsWith("Jube.BackgroundJobs/", StringComparison.Ordinal)
                            && Code(w).Contains(HeldLoopCall, StringComparison.Ordinal))
                .Select(s => Path.GetFileNameWithoutExtension(s))
                .Should().BeEquivalentTo(["DynamicEnvironmentRefreshService", "PlatformHoldMonitor"],
                    "only the jobs that serve a platform hold run through it");

            entries.Select(s => s.Type).Distinct().Should().BeEquivalentTo(plain.Keys,
                "a class that runs a background job must be started from a ComposeJobs list in Startup, and only those. "
                + HowToInstrument);

            startListShape.Count(startup).Should()
                .Be(entries.Count, "every entry of the start list must be in the shape this test reads");

            entries.Select(s => s.Name).Should().OnlyHaveUniqueItems("a job started twice is counted twice");

            foreach (var (type, code) in plain)
            {
                var registered = loopRegistration.Matches(code).Select(m => JobName(m.Groups["name"].Value))
                    .Distinct().ToList();

                var listed = entries.Where(w => w.Type == type).ToList();

                listed.Select(s => s.Name).Should().BeEquivalentTo(registered,
                    $"every job {type} registers must be started under that name, which is the name the coordinator records");
                var shortName = jobSuffix.Replace(type, string.Empty);

                registered.Should().OnlyContain(n => n.StartsWith($"{type}:", StringComparison.Ordinal)
                                                     || n.StartsWith($"{shortName}:", StringComparison.Ordinal)
                                                     || n == shortName,
                    "the job keeps the name of its class");

                foreach (var (_, method, name, _) in listed)
                {
                    var body = Regex.Match(code,
                        $@"public (async )?Task {method}\(CancellationToken token\)(?<body>.*?)(?=\n        (public|private) |\z)",
                        RegexOptions.Singleline).Groups["body"].Value;

                    JobName(loopRegistration.Match(body).Groups["name"].Value).Should()
                        .Be(name, $"{type}.{method} must run under the name it is started under");
                }

                registrations.Should().Contain($"services.AddSingleton<{type}>();");
            }
        }

        private static bool IsPlainBackgroundJob(string path)
        {
            var code = Code(path);

            return code.Contains(LoopCall, StringComparison.Ordinal)
                   || code.Contains(HeldLoopCall, StringComparison.Ordinal)
                   || (path.EndsWith("Jobs.cs", StringComparison.Ordinal) && oneShotRegistration.IsMatch(code))
                   || plainJobsWithoutALoop.Contains(Path.GetFileNameWithoutExtension(path));
        }

        [Fact]
        public void TheLoopLeavesStartedAndEndedToWhoeverStartedTheJob()
        {
            var loop = Code(Path.Combine(Root, "Jube.BackgroundJobs", "BackgroundJobLoop.cs"));

            loop.Should().NotContain("job.Started(").And.NotContain("job.Ended(");

            foreach (var path in ProductionSources().Where(IsPlainBackgroundJob))
            {
                Code(path).Should().NotContain(".Started(").And.NotContain(".Ended(",
                    "the task coordinator already records the worker, and a second call would count it twice");
            }
        }

        [Fact]
        public void EveryTaskStarterThatLoopsStartsARunPerCycle()
        {
            var directories = new[]
            {
                Path.Combine(Root, "Jube.Engine", "BackgroundTasks", "TaskStarters"),
                Path.Combine(Root, "Jube.Engine", "EntityAnalysisModelManager", "BackgroundTasks", "TaskStarters")
            };

            var starters = directories
                .SelectMany(d => Directory.EnumerateFiles(d, "*Starter.cs", SearchOption.TopDirectoryOnly))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            starters.Should().NotBeEmpty("the task starter directories must be found");

            var offenders = starters
                .Select(path => (Source: path, Text: Code(path)))
                .Where(w => whileStatement.IsMatch(w.Text)
                            && !taskStarterAllowList.ContainsKey(Path.GetFileName(w.Source)))
                .Where(w => !registerCall.IsMatch(w.Text) || !runStarted.IsMatch(w.Text))
                .Select(s => Relative(s.Source))
                .ToList();

            offenders.Should().BeEmpty(
                "a task starter that loops is started through TaskCoordinator.RunAsync, which only records that the "
                + "task is alive; each pass round the loop must also start a run so that a task that is stuck or "
                + "failing shows its runs, items and failures. Not instrumented per cycle: "
                + string.Join("; ", offenders) + ". " + HowToInstrument);
        }

        [Fact]
        public void NoUnreviewedFireAndForgetTaskExistsInProductionCode()
        {
            var found = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var path in ProductionSources())
            {
                var count = fireAndForget.Count(Code(path));

                if (count > 0)
                {
                    found[Relative(path)] = count;
                }
            }

            var unreviewed = found
                .Where(f => !fireAndForgetAllowList.TryGetValue(f.Key, out var allowed) || allowed.Count != f.Value)
                .Select(f => $"{f.Key} has {f.Value} (reviewed: " +
                             $"{(fireAndForgetAllowList.TryGetValue(f.Key, out var a) ? a.Count : 0)})")
                .ToList();

            unreviewed.Should().BeEmpty(
                "a Task.Run, Task.Factory.StartNew, new Thread or new Timer that nobody awaits is a job that can die "
                + "or fail without a trace. Unreviewed: " + string.Join("; ", unreviewed) + ". "
                + "Instrument it so that it shows on the Performance page, then add its file and count to the "
                + "fireAndForgetAllowList in this test with the reason. " + HowToInstrument);

            var stale = fireAndForgetAllowList
                .Where(a => !found.TryGetValue(a.Key, out var count) || count != a.Value.Count)
                .Select(a => a.Key)
                .ToList();

            stale.Should().BeEmpty(
                "these allow-list entries no longer match the source, so remove them or correct the count: "
                + string.Join(", ", stale));
        }

        private static readonly Regex registerCall = new(@"[bB]ackgroundJobs\.Register\(");

        private static readonly Regex startListEntry = new(
            """BackgroundJob\(taskCoordinator, dynamicEnvironment, log, (?<enable>"\w+"|null),\s*(?<name>JobWakeNames\.\w+|"[^"]+"),\s*services\.GetRequiredService<(?<type>\w+)>\(\)\.(?<method>Start\w*Async),\s*(?<token>stopping|drained)(,\s*services\.GetRequiredService<\k<type>>\(\)\.Prepare)?\)""");

        private static readonly Regex loopRegistration =
            new("""backgroundJobs\.Register\((?<name>JobWakeNames\.\w+|"[^"]+")""");

        private static readonly Regex oneShotRegistration = new(@"backgroundJobs\.Register\([^;]*,\s*true\);");

        private static readonly Regex fireAndForget =
            new(@"Task\.Run\(|Task\.Factory\.StartNew\(|new Thread\(|new Timer\(");

        private static readonly Regex startAllOnceStarted =
            new(@"ApplicationStarted\s*\.Register\(\(\) => StartAll\(jobsStartedOnceListening\)\)");

        private static readonly Regex startListShape = new(@"BackgroundJob\(taskCoordinator, dynamicEnvironment, log,");

        private static readonly Regex jobSuffix = new("(Service|Jobs)$");

        private static readonly Regex whileStatement = new(@"\bwhile\s*\(");

        private static readonly Regex runStarted = new(@"\.Start\(\)");
    }
}