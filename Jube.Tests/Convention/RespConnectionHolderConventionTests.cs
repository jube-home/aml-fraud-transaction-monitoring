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
    public sealed class RespConnectionHolderConventionTests
    {
        private const string Types = "ConnectionMultiplexer|IConnectionMultiplexer|IDatabase|ISubscriber";

        private static readonly Regex field = new(
            @"^ {8}(?:(?:private|internal|public|protected|static|readonly|volatile)\s+)*(?:" + Types +
            @")\??\s+\w+\s*(?:;|=(?!>))", RegexOptions.Compiled | RegexOptions.Multiline);

        private static readonly Regex primaryConstructor = new(
            @"(?:class|record)\s+\w+\s*\(([^)]*)\)", RegexOptions.Compiled);

        private static readonly Regex constructor = new(
            @"(?:public|internal|private|protected)\s+(\w+)\s*\(([^)]*)\)", RegexOptions.Compiled);

        private static readonly Regex typeInList = new(@"(?:^|[\s,(])(?:" + Types + @")\??\s+\w+",
            RegexOptions.Compiled);

        private static readonly Regex declaredType = new(@"\b(?:class|record|struct)\s+(\w+)", RegexOptions.Compiled);

        private static readonly Regex connectSite = new(
            @"ConnectionMultiplexer\.(?:Connect|ConnectAsync|SentinelConnect)\(", RegexOptions.Compiled);

        private static readonly HashSet<string> excludedDirectories = new(StringComparer.Ordinal)
        {
            "bin", "obj", "node_modules", ".claude", ".git", ".idea", ".vs", "worktrees"
        };

        private static readonly Dictionary<string, string> storesTheConnectionExemptions = new(StringComparer.Ordinal)
        {
            ["Jube.Engine/BackgroundTasks/TaskStarters/Metrics/RespMetricSampler.cs"] =
                "Creates its own multiplexer lazily with administrator rights and drops and rebuilds it whenever the connection string it reads at use has changed.",
            ["Jube.LoadTest/RespStatsSampler.cs"] =
                "A separate load test tool with its own connection to the server under test.",
            ["Jube.Cache/Orchestrator/Topology/RespAdminConnection.cs"] =
                "The orchestrator's own administrator connection, which RespOrchestrator disposes and rebuilds when the connection string it reads has changed.",
            ["Jube.CLI/RespMigration/RespStore.cs"] =
                "The command line key migration opens one connection to each of two servers for the length of one run and never follows a connection string change.",
            ["Jube.CLI/RespOrchestrator/RespOrchestratorPublishLoop.cs"] =
                "The command line failover harness measures what one unchanging connection sees across a failover, and lives only for that run.",
            ["Jube.CLI/RespOrchestrator/RespOrchestratorWriterLoop.cs"] =
                "The command line failover harness measures what one unchanging connection sees across a failover, and lives only for that run.",
            ["Jube.ResilientRespConnection/RespConnectionHolder.cs"] =
                "The holder itself: its convenience constructor wraps one multiplexer in the connection it then swaps.",
            ["Jube.ResilientRespConnection/Models/RespConnection.cs"] =
                "The value object the holder swaps: one multiplexer, its optional Sentinel multiplexer and its database handle, never mutated.",
            ["Jube.ResilientRespConnection/ResilientRespConnection.cs"] =
                "The fixed-multiplexer constructor kept for callers that never reconnect; the platform builds it from the holder.",
            ["Jube.ResilientRespConnection/ResilientRespDatabase.cs"] =
                "The fixed database constructor wraps the handle in a delegate for fakes and fixed connections; the platform builds it from a delegate that reads the holder.",
            ["Jube.Service/RespKeyActivity/RespKeyActivityRepository.cs"] =
                "Created and disposed per request by the key activity service, which reads the connection string at that time.",
            ["Jube.Service/RespSentinel/RespSentinelClient.cs"] =
                "Created and disposed per request by the Sentinel administrator service, which reads the connection string at that time."
        };

        private static readonly Dictionary<string, string> connectSiteExemptions = new(StringComparer.Ordinal)
        {
            ["Jube.App/Startup.cs"] =
                "The DataProtection key ring backplane: changing the key ring store while running is out of scope, so it needs a restart.",
            ["Jube.Cache/CacheService.cs"] =
                "The one place the platform's own connection is built, at start and by ReconnectAsync, through the same method.",
            ["Jube.Cache/Orchestrator/Topology/RespAdminConnection.cs"] =
                "The orchestrator's own administrator connection, rebuilt by RespOrchestrator when the connection string it reads has changed.",
            ["Jube.CLI/RespMigration/RespStore.cs"] =
                "The command line key migration opens one connection to each of two servers for the length of one run.",
            ["Jube.CLI/RespOrchestrator/RespOrchestratorRunnerCommand.cs"] =
                "The command line failover harness opens one connection for the length of one run and follows the failover on it.",
            ["Jube.Engine/BackgroundTasks/TaskStarters/Metrics/RespMetricSampler.cs"] =
                "The sampler's own administrator connection, rebuilt when the connection string it reads has changed.",
            ["Jube.LoadTest/RespStatsSampler.cs"] =
                "A separate load test tool with its own connection to the server under test.",
            ["Jube.Service/RespKeyActivity/RespKeyActivityRepository.cs"] =
                "A per request connection built from the connection string read at that time.",
            ["Jube.Service/RespSentinel/RespSentinelClient.cs"] =
                "A per request Sentinel connection built from the connection string read at that time."
        };

        private static string Root => PenTestPaths.RepositoryRoot;

        private static IReadOnlyDictionary<string, string> Sources()
        {
            var sources = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var project in Directory.EnumerateDirectories(Root, "Jube.*", SearchOption.TopDirectoryOnly))
            {
                if (Path.GetFileName(project) == "Jube.Tests")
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

            foreach (var child in Directory.EnumerateDirectories(directory)
                         .Where(w => !excludedDirectories.Contains(Path.GetFileName(w))))
            {
                foreach (var file in Walk(child))
                {
                    yield return file;
                }
            }
        }

        private static bool StoresTheConnection(string source)
        {
            if (field.IsMatch(source))
            {
                return true;
            }

            if (primaryConstructor.Matches(source).Any(a => typeInList.IsMatch(a.Groups[1].Value)))
            {
                return true;
            }

            var declared = declaredType.Matches(source).Select(s => s.Groups[1].Value).ToHashSet();

            return constructor.Matches(source)
                .Any(a => declared.Contains(a.Groups[1].Value) && typeInList.IsMatch(a.Groups[2].Value));
        }

        [Fact]
        public void NoClassStoresAMultiplexerDatabaseOrSubscriberAtConstructionExceptTheClassifiedOnes()
        {
            var offenders = Sources()
                .Where(w => StoresTheConnection(w.Value) && !storesTheConnectionExemptions.ContainsKey(w.Key))
                .Select(s => s.Key).Order(StringComparer.Ordinal).ToList();

            offenders.Should().BeEmpty(
                "a connection captured at construction cannot follow a new RESP connection string; take it from the RespConnectionHolder at use, or classify the file here with a reason");
        }

        [Fact]
        public void NoStoresTheConnectionExemptionIsStale()
        {
            var sources = Sources();

            storesTheConnectionExemptions.Keys
                .Where(w => !sources.TryGetValue(w, out var source) || !StoresTheConnection(source))
                .Should().BeEmpty();
        }

        [Fact]
        public void EveryPlaceThatOpensAMultiplexerIsClassified()
        {
            var offenders = Sources()
                .Where(w => connectSite.IsMatch(w.Value) && !connectSiteExemptions.ContainsKey(w.Key))
                .Select(s => s.Key).Order(StringComparer.Ordinal).ToList();

            offenders.Should().BeEmpty(
                "a new connection to the RESP server must either follow the holder or be classified here with a reason");
        }

        [Fact]
        public void NoConnectSiteExemptionIsStale()
        {
            var sources = Sources();

            connectSiteExemptions.Keys
                .Where(w => !sources.TryGetValue(w, out var source) || !connectSite.IsMatch(source))
                .Should().BeEmpty();
        }

        [Fact]
        public void TheHolderIsTheOnlyTypeThatSwapsTheConnectionAndOnlyCacheServiceCallsIt()
        {
            var sources = Sources();

            sources.Where(w =>
                    w.Value.Contains(".SwapAsync(") &&
                    !w.Key.EndsWith("RespConnectionHolder.cs", StringComparison.Ordinal))
                .Select(s => s.Key).Should().BeEquivalentTo("Jube.Cache/CacheService.cs");
        }
    }
}