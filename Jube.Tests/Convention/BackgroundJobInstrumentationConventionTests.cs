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
using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.App.Code;
using Jube.Test.Security.PenTest;
using Microsoft.Extensions.Hosting;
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
            + "3) when the loop or service ends, job.Ended(ex) (a periodic hosted service can instead derive from "
            + "HostedJobService, which does all three). "
            + "Only if a job genuinely cannot be instrumented, add it to the allow-list in this test with a reason.";

        private static readonly Regex RegisterCall = new(@"[bB]ackgroundJobs\.Register\(", RegexOptions.Compiled);

        private static readonly Dictionary<string, string> hostedServiceAllowList = new(StringComparer.Ordinal);

        private static readonly Dictionary<string, string> taskStarterAllowList = new(StringComparer.Ordinal);

        private static readonly Dictionary<string, (int Count, string Reason)> FireAndForgetAllowList =
            new(StringComparer.Ordinal)
            {
                ["Jube.App/Code/ClientAssetCompressor.cs"] =
                    (2, "Awaited CPU offload of two compressions inside one method; the caller observes the result."),
                ["Jube.App/Code/ClientAssetPublisher.cs"] =
                    (2, "Instrumented: jobs ClientAssetPublisher:Publish and ClientAssetPublisher:Compress, one shot."),
                ["Jube.App/Middlewares/HybridAuthorisationHandler.cs"] =
                    (1, "Awaited CPU offload inside a request; the caller observes the result."),
                ["Jube.App/Startup.cs"] =
                    (1, "Instrumented: job Startup:WireSchemaWarmup, one shot."),
                ["Jube.Cache/Resp/CachePayloadRepository.cs"] =
                    (2, "Instrumented: the local cache timer (new Timer, then Task.Run) records job LocalCacheInstanceTimer."),
                ["Jube.Engine/AdvancedAnalytics/Training/AdvancedAnalyticsDedicatedThread.cs"] =
                    (1, "A dedicated thread for one training computation; it returns a Task that the training run awaits."),
                ["Jube.Engine/AdvancedAnalytics/Training/AdvancedAnalyticsTrainingWorker.cs"] =
                    (1, "Instrumented: job AdvancedAnalyticsTrainingRun, one run per launched training run."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/AmqpTaskStarter.cs"] =
                    (1, "Shutdown teardown of the RabbitMQ consumer; runs once, catches and logs at Error."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/NotificationsViaAmqpStarter.cs"] =
                    (1, "Instrumented: job NotificationsViaAmqpTask, one run per message."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/ProcessesViaAmqpStarter.cs"] =
                    (1, "Instrumented: job ProcessesViaAmqpTask, one run per message."),
                ["Jube.Engine/EntityAnalysisModelInvoke/Simulation/InlineScriptRunner.cs"] =
                    (1, "Awaited, with a timeout, to run a user script off the caller; the caller observes the result."),
                ["Jube.Engine/EntityAnalysisModelInvoke/Response/ResponseScriptRunner.cs"] =
                    (1, "Awaited, with a timeout, to run a user script off the caller; the caller observes the result."),
                ["Jube.Engine/EntityAnalysisModelManager/BackgroundTasks/TaskStarters/BacktestHeartbeat.cs"] =
                    (1, "Instrumented: job EntityBacktestHeartbeat, one run per heartbeat."),
                ["Jube.Engine/Exhaustive/Stages/AnomalyDetectionStage.cs"] =
                    (1, "Awaited CPU offload of one anomaly run; the caller observes the result."),
                ["Jube.Engine/Helpers/HoldLegRecorder.cs"] =
                    (1, "Instrumented: job HoldLegRecorder, one shot, one run per launch."),
                ["Jube.Engine/InboundQueue/AmqpInboundConsumer.cs"] =
                    (1, "Instrumented: job AmqpTask, one run per message handled."),
                ["Jube.Monitoring/Program.cs"] =
                    (1, "Separate process with no way to flush job counters; the sampling loop logs each failed cycle to the error stream."),
                ["Jube.Parser/Compiler/RuleSandbox.cs"] =
                    (1, "Awaited, with a timeout, to run a rule off the caller; the caller observes the result."),
                ["Jube.Service/Agent/AdvancedAnalyticsTools/DistributionsAndHistograms/FitScoring.cs"] =
                    (1, "Awaited CPU offload with a timeout; the caller observes the result."),
                ["Jube.Service/AskJoobyConversation/AskJoobyConversationService.cs"] =
                    (2, "One is instrumented (job AskJoobyCompaction, one shot); the other is a stream pump that is awaited and reports errors through its channel."),
                ["Jube.Service/AskJoobyTurnControl/AskJoobyTurnSupervisor.cs"] =
                    (1, "Instrumented: job AskJoobyTurnSupervisor, one worker per live turn."),
                ["Jube.Service/Process/ProcessStepWorker.cs"] =
                    (1, "Instrumented: job ProcessWorker:LockExtender, one run per lock extension."),
                ["Jube.TaskCancellation/TaskCoordinator.cs"] =
                    (1, "The coordinator itself: it registers every task it runs as a background job."),
                ["Jube.TaskCancellation/TaskHelper/TaskHelper.cs"] =
                    (1, "Awaited helper that measures a task; the caller observes the result.")
            };

        private static readonly Regex fireAndForget = new(
            @"Task\.Run\(|Task\.Factory\.StartNew\(|new Thread\(|new Timer\(", RegexOptions.Compiled);

        private static readonly HashSet<string> excludedDirectories = new(StringComparer.Ordinal)
        {
            "bin", "obj", "node_modules", ".claude", ".git", ".idea", ".vs", "worktrees"
        };

        private static string Root => PenTestPaths.RepositoryRoot;

        private static IEnumerable<string> ProductionSources()
        {
            foreach (var project in Directory.EnumerateDirectories(Root, "Jube.*", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileName(project);

                if (name is "Jube.Tests" or "Jube.LoadTest")
                {
                    continue;
                }

                foreach (var file in Walk(project))
                {
                    yield return file;
                }
            }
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
                            && !l.TrimStart().StartsWith("*", StringComparison.Ordinal)));
        }

        private static string Relative(string path)
        {
            return Path.GetRelativePath(Root, path).Replace('\\', '/');
        }

        private static IEnumerable<Assembly> JubeAssemblies()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var dll in Directory.EnumerateFiles(AppContext.BaseDirectory, "Jube.*.dll"))
            {
                var name = Path.GetFileNameWithoutExtension(dll);

                if (name.StartsWith("Jube.Test", StringComparison.Ordinal) || !seen.Add(name))
                {
                    continue;
                }

                Assembly assembly;

                try
                {
                    assembly = Assembly.LoadFrom(dll);
                }
                catch (Exception ex) when (ex is BadImageFormatException or FileLoadException or FileNotFoundException)
                {
                    continue;
                }

                yield return assembly;
            }
        }

        private static IEnumerable<Type> LoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(t => t != null)!;
            }
        }

        [Fact]
        public void EveryHostedServiceIsInstrumentedAsABackgroundJob()
        {
            var sources = ProductionSources().ToList();

            var hostedServices = JubeAssemblies()
                .SelectMany(LoadableTypes)
                .Where(t => t is { IsClass: true, IsAbstract: false }
                            && typeof(IHostedService).IsAssignableFrom(t))
                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                .ToList();

            hostedServices.Should().NotBeEmpty("the product hosts services and the scan must find them");
            hostedServices.Should().Contain(t => t.Name == "GraphJobs");

            var offenders = new List<string>();

            foreach (var type in hostedServices)
            {
                if (hostedServiceAllowList.ContainsKey(type.FullName!) || typeof(HostedJobService).IsAssignableFrom(type))
                {
                    continue;
                }

                var simpleName = Regex.Escape(type.Name.Split('`')[0]);
                var declaration = new Regex($@"\b(class|record)\s+{simpleName}\b");

                var file = sources.FirstOrDefault(p => declaration.IsMatch(File.ReadAllText(p)));

                if (file == null || !RegisterCall.IsMatch(Code(file)))
                {
                    offenders.Add($"{type.FullName} ({(file == null ? "source not found" : Relative(file))})");
                }
            }

            offenders.Should().BeEmpty(
                "every hosted service must appear on the Performance page so that a service that is dead, stuck, "
                + "failing or idle is visible. Not instrumented: " + string.Join("; ", offenders) + ". "
                + HowToInstrument);
        }

        [Fact]
        public void EveryTaskStarterThatLoopsStartsARunPerCycle()
        {
            var directories = new[]
            {
                Path.Combine(Root, "Jube.Engine", "BackgroundTasks", "TaskStarters"),
                Path.Combine(Root, "Jube.Engine", "EntityAnalysisModelManager", "BackgroundTasks", "TaskStarters")
            };

            var loop = new Regex(@"\bwhile\s*\(", RegexOptions.Compiled);
            var run = new Regex(@"\.Start\(\)", RegexOptions.Compiled);

            var starters = directories
                .SelectMany(d => Directory.EnumerateFiles(d, "*Starter.cs", SearchOption.TopDirectoryOnly))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            starters.Should().NotBeEmpty("the task starter directories must be found");

            var offenders = new List<string>();

            foreach (var path in starters)
            {
                var code = Code(path);

                if (!loop.IsMatch(code) || taskStarterAllowList.ContainsKey(Path.GetFileName(path)))
                {
                    continue;
                }

                if (!RegisterCall.IsMatch(code) || !run.IsMatch(code))
                {
                    offenders.Add(Relative(path));
                }
            }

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
                var count = fireAndForget.Matches(Code(path)).Count;

                if (count > 0)
                {
                    found[Relative(path)] = count;
                }
            }

            var unreviewed = found
                .Where(f => !FireAndForgetAllowList.TryGetValue(f.Key, out var allowed) || allowed.Count != f.Value)
                .Select(f => $"{f.Key} has {f.Value} (reviewed: " +
                             $"{(FireAndForgetAllowList.TryGetValue(f.Key, out var a) ? a.Count : 0)})")
                .ToList();

            unreviewed.Should().BeEmpty(
                "a Task.Run, Task.Factory.StartNew, new Thread or new Timer that nobody awaits is a job that can die "
                + "or fail without a trace. Unreviewed: " + string.Join("; ", unreviewed) + ". "
                + "Instrument it so that it shows on the Performance page, then add its file and count to the "
                + "FireAndForgetAllowList in this test with the reason. " + HowToInstrument);

            var stale = FireAndForgetAllowList
                .Where(a => !found.TryGetValue(a.Key, out var count) || count != a.Value.Count)
                .Select(a => a.Key)
                .ToList();

            stale.Should().BeEmpty(
                "these allow-list entries no longer match the source, so remove them or correct the count: "
                + string.Join(", ", stale));
        }
    }
}
