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
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class PlatformHoldCoverageConventionTests
    {
        private const string BackgroundJobLoopSource = "Jube.BackgroundJobs/BackgroundJobLoop.cs";
        private const string LoopCall = "BackgroundJobLoop.RunAsync(";

        private static readonly Regex backgroundWork = new(
            @"[tT]askCoordinator\.RunAsync\(|[bB]ackgroundJobs\.Register\(|Task\.Run\(|Task\.Factory\.StartNew\(|new Timer\(|PeriodicTimer|\.ContinueWith\(|Received \+=",
            RegexOptions.Compiled);

        private static readonly Regex gateReference = new(@"PlatformHoldGate\s*\.", RegexOptions.Compiled);

        private static readonly Regex gateWait = new(@"PlatformHoldGate\s*\.\s*Wait(?:Within)?(?:Run)?Async\(",
            RegexOptions.Compiled);

        private static readonly Regex noToken = new(@"^(?:CancellationToken\.None|default(?:\(CancellationToken\))?)$",
            RegexOptions.Compiled);

        private static readonly Regex launcherCall = new(@"[tT]askCoordinator\.RunAsync\(", RegexOptions.Compiled);
        private static readonly Regex instantiation = new(@"new ([A-Z]\w+)\(", RegexOptions.Compiled);
        private static readonly Regex typeDeclaration = new(@"\b(?:class|record)\s+([A-Z]\w*)", RegexOptions.Compiled);
        private static readonly Regex startMethod = new(@"Task\s+(StartAsync|RunAsync)\(", RegexOptions.Compiled);

        private static readonly HashSet<string> excludedDirectories = new(StringComparer.Ordinal)
        {
            "bin", "obj", "node_modules", ".claude", ".git", ".idea", ".vs", "worktrees"
        };

        private static readonly Dictionary<string, PlatformHoldCoverageEntry> classification =
            new(StringComparer.Ordinal)
            {
                ["Jube.RespMessageQueue/RespMessageQueueConnection.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "The heartbeat must keep beating while held or a parked consumer's batch is taken from it; it writes only the process's own expiring key, and the sweep that moves ids is skipped while the host's SweepSuspended function says held."),
                ["Jube.Service/AskJoobyRoutingWarmup/RoutingExemplarWarmupJobs.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "A one-shot start-up job that warms an in-memory routing index and touches no store."),
                ["Jube.App/Code/ClientAssetCompressor.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "A one-shot start-up job that compresses files already in memory and touches no store."),
                ["Jube.Service/EnvironmentSettingRefresh/DynamicEnvironmentRefreshService.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Must keep running while held: the migration sets the new connection string through it."),
                ["Jube.App/Code/RespConnectionStringChangeReaction.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Must run while held: the migration sets the new RESP connection string mid-hold and the reconnect is what moves the platform to the new server."),
                ["Jube.App/Code/SvirfdStartup.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "A one-shot start-up job that starts the IP intelligence index and touches no store."),
                ["Jube.App/Middlewares/HybridAuthorisationHandler.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.RequestScoped,
                        "A CPU offload awaited inside a request, which the platform hold middleware already turns away."),
                ["Jube.Cache/CacheService.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Builds the repositories during boot, after the boot wait and before the monitor starts; the store work it starts in CachePayloadRepository waits. ReconnectAsync moves the connection while held on purpose and touches no application data."),
                ["Jube.Cache/Orchestrator/RespOrchestrator.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "The RESP high availability control loop must keep running while held because a primary that dies during a hold must still be replaced, and it touches no application data; the writer of its Postgres rows waits at the gate."),
                ["Jube.Cache/Orchestrator/Topology/RespAdminConnection.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "The continuation only observes the fault of an abandoned command. The connection belongs to the RESP high availability control loop, which must keep running while held because a primary that dies during a hold must still be replaced, and it touches no application data."),
                ["Jube.Cache/Resp/CacheActivationWatcherPublishSubscribe.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "The activation watcher listener reads a RESP subscription and writes only to memory."),
                ["Jube.Cache/Resp/CacheCallbackPublishSubscribe.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "The callback publish and subscribe listeners and the timeout sweeper work in memory."),
                ["Jube.CLI/RespOrchestrator/RespOrchestratorPublishLoop.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "A separate command line failover harness outside the platform process; it publishes only to its own test channel and must keep measuring through whatever the server is doing."),
                ["Jube.CLI/RespOrchestrator/RespOrchestratorWriterLoop.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "A separate command line failover harness outside the platform process; it writes only expiring test keys of its own and must keep measuring through whatever the server is doing."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/AmqpTaskStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to AmqpInboundConsumer, which cancels its consumer on a hold and consumes again on release, and whose stop does not wait for handlers parked at the gate."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/AsyncHttpContextCorrelationStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/InboundQueueTaskStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to InboundQueueConsumer.RunAsync, which waits before every claim."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/NotificationsViaConcurrentQueueStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/ProcessesViaConcurrentQueueStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/WebhooksViaConcurrentQueueStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/CaseCreationTaskStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/HoldLegStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/BackgroundTasks/TaskStarters/TaggingStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/EntityAnalysisModelManager/BackgroundTasks/TaskStarters/ArchiverTaskStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/EntityAnalysisModelManager/BackgroundTasks/TaskStarters/PersistToActivationWatcherPollingTaskStarter.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Delegates to RespMessageQueueRelay.RunAsync, which waits before every dequeue."),
                ["Jube.Engine/Engine.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Only launches tasks; each starter it launches carries its own wait."),
                ["Jube.Engine/Observability/RespHighAvailability/RespOrchestratorSettingsSource.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Reads settings held in memory and resolves etcd host names for the RESP high availability control loop, which must keep running while held; it touches no store."),
                ["Jube.Engine/EntityAnalysisModelInvoke/ImplicitAsync/ImplicitAsyncInvocationTracker.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Observes tasks already in flight and touches no store; the invocation it tracks waits at the gate itself."),
                ["Jube.Engine/EntityAnalysisModelInvoke/Response/ResponseScriptRunner.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "Runs a user script off the caller thread inside an invocation that has already passed the gate."),
                ["Jube.Engine/EntityAnalysisModelInvoke/Simulation/InlineScriptRunner.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "Runs a user script off the caller thread inside an invocation that has already passed the gate."),
                ["Jube.Engine/EntityAnalysisModelManager/EntityAnalysisModelManager.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Only launches tasks; each starter it launches carries its own wait."),
                ["Jube.Engine/Exhaustive/Stages/AnomalyDetectionStage.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "A CPU offload awaited inside a training run that waits at its own gate."),
                ["Jube.Monitoring/Program.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "A separate process that cannot use the in-process gate; it reads the live PlatformHold row itself through PlatformHoldProbe at the top of every interval and skips its writes while held."),
                ["Jube.Parser/Compiler/RuleSandbox.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "Compiles and runs a rule off the caller thread and touches no store."),
                ["Jube.Rag/Embedding/RagEmbeddingClient.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "A client of the embedding engine with no store of its own; the RAG corpus sync that calls it waits at the gate before every slice it sends."),
                ["Jube.Rag/Embedding/RagEmbeddingDelayTimeProvider.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "The timer a test hands the embedding client so that its Polly waits run on an injected delay; it touches no store and is never created in production."),
                ["Jube.Service/Query/RagCorpusSync/RagCorpusSyncRun.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "Reports the progress of the run that owns it, to the log and to its own RagHash row; the run itself waits at the gate before every batch of the sync."),
                ["Jube.Service/Agent/AdvancedAnalyticsTools/DistributionsAndHistograms/FitScoring.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.RequestScoped,
                        "A CPU offload awaited inside an agent tool call, which the platform hold middleware already turns away."),
                ["Jube.Service/AskJoobyConversation/Pdf/AskJoobyPdfExtractionGate.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "A bounded CPU offload that reads an attachment already in memory and touches no store."),
                ["Jube.Svirfd/Library/Feed/SnapshotReader.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "A CPU offload that decodes a downloaded snapshot into memory and touches no store."),
                ["Jube.Svirfd/Library/Store/IndexStore.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "Rebuilds the in memory address type model of the IP intelligence index and touches no store."),
                ["Jube.Svirfd/Library/SvirfdClient.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "The vendored IP intelligence client keeps its in memory index and its own cache directory current from the feed; it touches neither Postgres nor RESP."),
                ["Jube.TaskCancellation/TaskCoordinator.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.Exempt,
                        "The coordinator itself: it runs tasks that carry their own waits and must keep supervising them while held."),
                ["Jube.TaskCancellation/TaskHelper/TaskHelper.cs"] =
                    new PlatformHoldCoverageEntry(PlatformHoldCoverageKind.InMemoryOnly,
                        "Measures a task the caller has already started; it starts no store work of its own.")
            };

        private static string Root => PenTestPaths.RepositoryRoot;

        private static Dictionary<string, string> Sources()
        {
            var sources = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var project in Directory.EnumerateDirectories(Root, "Jube.*", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileName(project);

                if (name is "Jube.Tests" or "Jube.LoadTest")
                {
                    continue;
                }

                foreach (var file in Walk(project))
                {
                    sources[Path.GetRelativePath(Root, file).Replace('\\', '/')] = File.ReadAllText(file);
                }
            }

            return sources;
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

        private static HashSet<string> LaunchedFiles(Dictionary<string, string> sources)
        {
            var declaredIn = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (var (path, text) in sources)
            {
                foreach (Match match in typeDeclaration.Matches(text))
                {
                    if (!declaredIn.TryGetValue(match.Groups[1].Value, out var list))
                    {
                        declaredIn[match.Groups[1].Value] = list = [];
                    }

                    list.Add(path);
                }
            }

            var launched = new HashSet<string>(StringComparer.Ordinal);

            foreach (var launcher in sources.Where(w => launcherCall.IsMatch(w.Value)))
            {
                foreach (Match created in instantiation.Matches(launcher.Value))
                {
                    if (!declaredIn.TryGetValue(created.Groups[1].Value, out var files))
                    {
                        continue;
                    }

                    foreach (var file in files.Where(f => startMethod.IsMatch(sources[f])))
                    {
                        launched.Add(file);
                    }
                }
            }

            return launched;
        }

        private static IReadOnlyList<string> BackgroundWorkFiles(Dictionary<string, string> sources)
        {
            var launched = LaunchedFiles(sources);

            return
            [
                .. sources.Where(w => backgroundWork.IsMatch(w.Value) || launched.Contains(w.Key))
                    .Select(s => s.Key)
                    .Order(StringComparer.Ordinal)
            ];
        }

        private static bool CoveredByTheJobLoop(Dictionary<string, string> sources, string path)
        {
            return sources[path].Contains(LoopCall, StringComparison.Ordinal)
                   && gateReference.IsMatch(sources[BackgroundJobLoopSource]);
        }

        [Fact]
        public void EveryBackgroundSourceWaitsAtTheGateOrIsClassified()
        {
            var sources = Sources();

            var unclassified = BackgroundWorkFiles(sources)
                .Where(path => !gateReference.IsMatch(sources[path]))
                .Where(path => !CoveredByTheJobLoop(sources, path))
                .Where(path => !classification.ContainsKey(path))
                .ToList();

            unclassified.Should().BeEmpty(
                "background work must wait at the platform hold gate, with await PlatformHoldGate.WaitAsync(name, token) "
                + "before the run starts, or be classified in this test as RequestScoped, InMemoryOnly or Exempt with a reason. "
                + "Unclassified: " + string.Join(", ", unclassified));
        }

        [Fact]
        public void TheClassificationHasNoStaleEntries()
        {
            var sources = Sources();
            var matching = BackgroundWorkFiles(sources).ToHashSet(StringComparer.Ordinal);

            var stale = classification.Keys
                .Where(path => !sources.TryGetValue(path, out var source)
                               || !matching.Contains(path)
                               || gateReference.IsMatch(source)
                               || CoveredByTheJobLoop(sources, path))
                .ToList();

            stale.Should().BeEmpty("an entry for a file that no longer matches, or that now waits, must be removed. "
                                   + "Stale: " + string.Join(", ", stale));
        }

        [Fact]
        public void EveryClassificationStatesItsReason()
        {
            classification.Where(w => string.IsNullOrWhiteSpace(w.Value.Reason)).Select(s => s.Key)
                .Should().BeEmpty();
        }

        [Fact]
        public void NothingIsDeferred()
        {
            classification.Where(w => w.Value.Kind == PlatformHoldCoverageKind.Deferred).Select(s => s.Key)
                .Should().BeEmpty("every item is either covered by the gate or exempt with a written reason");
        }

        [Fact]
        public void JubeMonitoringIsExemptBecauseItReadsTheHoldRowItself()
        {
            var sources = Sources();

            classification["Jube.Monitoring/Program.cs"].Kind.Should().Be(PlatformHoldCoverageKind.Exempt);
            classification["Jube.Monitoring/Program.cs"].Reason.Should().Contain("reads the live PlatformHold row");

            var program = sources["Jube.Monitoring/Program.cs"];
            var probe = sources["Jube.Monitoring/PlatformHoldProbe.cs"];

            program.Should().Contain("PlatformHoldProbe.ForConnectionString(");
            program.Should().Contain("platformHoldProbe.IsHeldAsync(");
            program.IndexOf("platformHoldProbe.IsHeldAsync(", StringComparison.Ordinal)
                .Should().BeLessThan(program.IndexOf("DataConnectionDbContext.GetNgpsqlDbContextDataConnection",
                    StringComparison.Ordinal), "the hold is read before the interval's connection is opened");
            probe.Should().Contain("select \\\"Held\\\" from \\\"PlatformHold\\\"");
            probe.Should().Contain("PostgresErrorCodes.UndefinedTable");
            File.ReadAllText(Path.Join(Root, "Jube.Monitoring/Jube.Monitoring.csproj"))
                .Should().NotContain("Jube.App.csproj");
        }

        [Theory]
        [InlineData("Jube.Engine/BackgroundTasks/TaskStarters/ApplicationLogEntryStarter.cs")]
        [InlineData("Jube.Engine/Helpers/RespMessageQueueRelay.cs")]
        [InlineData("Jube.Engine/InboundQueue/AmqpInboundConsumer.cs")]
        [InlineData("Jube.Engine/EntityAnalysisModelManager/BackgroundTasks/TaskStarters/ModelSyncTaskStarter.cs")]
        [InlineData("Jube.Engine/AdvancedAnalytics/Training/AdvancedAnalyticsTrainingWorker.cs")]
        [InlineData("Jube.App/Code/Waf/WafAttackFlushService.cs")]
        [InlineData("Jube.App/Code/ShutdownSequence.cs")]
        [InlineData("Jube.Service/AskJoobyTurnControl/AskJoobyTurnSupervisor.cs")]
        public void EveryDrainOnStopSkipsItsStoreWorkWhileHeld(string path)
        {
            Sources()[path].Should().Contain("PlatformHoldShutdown.SkipsStoreWork(");
        }

        [Theory]
        [InlineData("Jube.App/Endpoints/Query/ServiceChangeStreamEndpoints.cs")]
        [InlineData("Jube.App/Endpoints/Query/WatcherStreamEndpoints.cs")]
        public void ServerSentEventStreamsEndCleanlyWhileHeldBeforeTouchingAStore(string path)
        {
            var text = Sources()[path];

            Regex.Count(text, @"PlatformHoldStreamGuard\.EndsTheStream\(")
                .Should().BeGreaterThanOrEqualTo(2);
            text.IndexOf("PlatformHoldStreamGuard.EndsTheStream(",
                text.IndexOf("while (!cancellationTokenSource", StringComparison.Ordinal),
                StringComparison.Ordinal).Should().BeGreaterThan(0);
        }

        [Fact]
        public void TheClientBuildAssetMiddlewareFallsThroughWhileHeldBeforeReadingTheStore()
        {
            var text = Sources()["Jube.App/Middlewares/ClientBuildAssetMiddleware.cs"];

            text.IndexOf("PlatformHoldGate.IsHeld()", StringComparison.Ordinal).Should().BeGreaterThan(0)
                .And.BeLessThan(text.IndexOf("store.TryGetAsync(", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("PlatformHoldGate.WaitAsync(\"x\", CancellationToken.None)", true)]
        [InlineData("PlatformHoldGate.WaitAsync(\"x\", default)", true)]
        [InlineData("PlatformHoldGate.WaitWithinRunAsync(\"x\", default(CancellationToken))", true)]
        [InlineData("var token = CancellationToken.None; await PlatformHoldGate.WaitAsync(\"x\", token)", true)]
        [InlineData("CancellationToken token = default; await PlatformHoldGate.WaitAsync(\"x\", token)", true)]
        [InlineData("await PlatformHoldGate.WaitAsync(\"x\", context.Services.TaskCoordinator.CancellationToken)",
            false)]
        [InlineData("var token = stoppingToken; await PlatformHoldGate.WaitAsync(\"x\", token)", false)]
        [InlineData("await PlatformHoldGate.WaitAsync(Name(\"a\", 1), token)", false)]
        public void TheTokenCheckSeesThroughAnAliasOfNone(string text, bool expected)
        {
            WaitsWithNoToken(text).Should().Be(expected);
        }

        private static bool WaitsWithNoToken(string text)
        {
            foreach (Match match in gateWait.Matches(text))
            {
                var depth = 1;
                var arguments = new List<string>();
                // codeql[cs/stringbuilder-creation-in-loop]
                var current = new System.Text.StringBuilder();
                var index = match.Index + match.Length;

                for (; index < text.Length && depth > 0; index++)
                {
                    var c = text[index];

                    if (c == '(')
                    {
                        depth++;
                    }
                    else if (c == ')')
                    {
                        depth--;

                        if (depth == 0)
                        {
                            break;
                        }
                    }
                    else if (c == ',' && depth == 1)
                    {
                        arguments.Add(current.ToString().Trim());
                        current.Clear();

                        continue;
                    }

                    current.Append(c);
                }

                arguments.Add(current.ToString().Trim());

                if (arguments.Count < 2)
                {
                    continue;
                }

                var token = arguments[1];

                if (noToken.IsMatch(token))
                {
                    return true;
                }

                if (Regex.IsMatch(token, @"^[A-Za-z_]\w*$")
                    && Regex.IsMatch(text,
                        $@"\b(?:var|CancellationToken)\s+{Regex.Escape(token)}\s*=\s*(?:CancellationToken\.None|default(?:\(CancellationToken\))?)\s*;"))
                {
                    return true;
                }
            }

            return false;
        }

        [Fact]
        public void TheBackgroundJobLoopWaitsBeforeEveryRun()
        {
            var text = Sources()[BackgroundJobLoopSource];

            Regex.Count(text, @"PlatformHoldGate\.WaitAsync\(").Should().BeGreaterThanOrEqualTo(2);

            var loop = text.IndexOf("while (!token", StringComparison.Ordinal);

            text.IndexOf("PlatformHoldGate.WaitAsync(", loop, StringComparison.Ordinal).Should().BePositive()
                .And.BeLessThan(text.IndexOf("RunCycleAsync(", loop, StringComparison.Ordinal));
        }

        [Fact]
        public void TheGateIsNeverWaitedOnWithNoCancellationToken()
        {
            var offenders = Sources()
                .Where(w => WaitsWithNoToken(w.Value))
                .Select(s => s.Key)
                .ToList();

            offenders.Should().BeEmpty("a wait in a loop that must stop at shutdown needs the loop's own token");
        }

        [Theory]
        [InlineData("Jube.Service/Query/FirstResponder/FirstResponderJob.cs")]
        [InlineData("Jube.Service/Query/SanctionEntryImport/SanctionEntryImportJob.cs")]
        [InlineData("Jube.Service/Query/ExhaustiveInstanceDatasetUpload/ExhaustiveInstanceDatasetUploadJob.cs")]
        [InlineData("Jube.Service/Query/PreservationOperation/PreservationOperationJob.cs")]
        [InlineData("Jube.Service/Query/ArchiveKeyReindex/ArchiveKeyReindexJob.cs")]
        [InlineData("Jube.Service/AskJoobyTurnControl/AskJoobyAbandonedTurnSweep.cs")]
        [InlineData("Jube.Service/AskJoobyTurnControl/AskJoobyTurnSupervisor.cs")]
        [InlineData("Jube.Engine/AdvancedAnalytics/Training/AdvancedAnalyticsTrainingWorker.cs")]
        [InlineData("Jube.Data/Repository/EntityAnalysisModelBacktestInstanceRepository.cs")]
        [InlineData("Jube.Data/Repository/CaseKeyJournalTagJobRepository.cs")]
        [InlineData(
            "Jube.Data/Query/GetNextEntityAnalysisModelsReprocessingRuleInstanceQuery/GetNextEntityAnalysisModelsReprocessingRuleInstanceQuery.cs")]
        public void EveryStaleSweepTreatsARowAsNotStaleUntilOneWindowAfterTheRelease(string path)
        {
            Sources()[path].Should().Contain("PlatformHoldStale.");
        }
    }
}