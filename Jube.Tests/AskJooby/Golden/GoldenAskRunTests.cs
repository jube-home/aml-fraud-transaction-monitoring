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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Routing;
using Jube.Data.Repository.Models;
using Jube.Process;
using Jube.Process.Guard;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Process;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json;
using Xunit;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Data.Query.GetRagBuildStampQuery;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Test.AskJooby.Golden
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class GoldenAskRunTests(DatabaseFixture fx) : IAsyncLifetime
    {
        public const string OutputVariable = "JubeGoldenOutputDirectory";
        public const string DemoTenantVariable = "JubeGoldenDemoTenant";
        public const string DemoUser = "Administrator";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly string connectionString =
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")
            ?? throw new InvalidOperationException(
                "Set JubeTestConnectionString (or ConnectionString) to run database-backed tests.");

        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private async Task<(int Tenant, string User)> UserAsync()
        {
            var (tenant, _) = await scenario.SeedTenantAsync();

            await using var db = fx.GetDbContext();
            var permissions = await db.PermissionSpecification.Select(s => s.Id).ToListAsync();

            return (tenant, await scenario.SeedUserAsync(tenant, [.. permissions]));
        }

        private async Task<GoldenRunRecord> RunAsync(GoldenAsk ask, IChatClient client, string mode, int tenantId,
            string userName, IEmbeddingGenerator<string, Embedding<float>>? embedder = null,
            ExemplarEmbeddingCache? exemplarCache = null)
        {
            var registered = false;

            if (Jube.Service.Process.ProcessServiceRegistry.Engine is null)
            {
                Jube.Service.Process.ProcessServiceRegistry.Register(new RecordingProcessEngine(),
                    new ProcessTenantMapper(), new ProcessDefinitionGuard());
                registered = true;
            }

            try
            {
                await using var db = fx.GetDbContext();

                var options = new GoldenRunOptions(userName, client, null, embedder,
                    exemplarCache ?? new ExemplarEmbeddingCache(), null,
                    TestDynamicEnvironment.Create(new Dictionary<string, string>()), connectionString, TestLog.NoOp,
                    localizers, new NullServiceChangeBus(), null, AskJoobyConversationOrigin.User, mode, null);

                var record = await new GoldenAskRunner(db).RunAsync(ask, options, CancellationToken.None);

                if (record.ConversationId is { } conversationId)
                {
                    scenario.Track(conversationId);
                }

                return record;
            }
            finally
            {
                if (registered)
                {
                    Jube.Service.Process.ProcessServiceRegistry.Clear();
                }
            }
        }

        private async Task<string> RagBuildAsync()
        {
            await using var db = fx.GetDbContext();

            return (await new GetRagBuildStampQuery(db).ExecuteAsync()).Stamp;
        }

        private static readonly string runStamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        private static void Write(GoldenResultsFile results, string mode)
        {
            var directory = Environment.GetEnvironmentVariable(OutputVariable);

            if (string.IsNullOrWhiteSpace(directory))
            {
                return;
            }

            Directory.CreateDirectory(directory);

            File.WriteAllText(Path.Combine(directory, $"golden-results-{mode}-{runStamp}.json"),
                JsonConvert.SerializeObject(results, GoldenCorpus.Settings));
        }

        [Fact]
        public async Task EveryScriptedAskRunsThroughTheRealTurnPathAndMeetsItsExpectationsAsync()
        {
            var engineBefore = Jube.Service.Process.ProcessServiceRegistry.Engine;
            var corpus = GoldenCorpus.Load();
            var (tenant, user) = await UserAsync();

            var results = new GoldenResultsFile
            {
                Mode = "scripted", RagBuild = await RagBuildAsync(), Model = "ScriptedModelClient",
                RunDate = DateTime.UtcNow.ToString("O")
            };

            foreach (var ask in corpus.Asks.Where(a => a.Script is not null))
            {
                AskJoobyRateLimiter.Reset();
                results.Runs.Add(await RunAsync(ask, GoldenScriptedClient.Build(ask), "scripted", tenant, user));
            }

            Write(results, "scripted");

            Jube.Service.Process.ProcessServiceRegistry.Engine.Should().BeSameAs(engineBefore,
                "the fake process engine the runner registered for its own turns is taken away again");

            results.Runs.Should().NotBeEmpty();

            var failed = results.Runs.Where(w => !w.Passed)
                .Select(s => $"{s.AskId} {s.CapabilityId}: {string.Join("; ", s.Failures)}").ToList();

            failed.Should().BeEmpty();
            results.Runs.Should().OnlyContain(r => r.Mode == "scripted" && r.RagBuild.StartsWith("rag-"));
        }

        [FactIfGoldenCapture]
        public async Task CaptureTheScriptedSeedAsksAsSeedCapturesAsync()
        {
            var directory = Environment.GetEnvironmentVariable(FactIfGoldenCaptureAttribute.Variable)!;
            var tenant = int.Parse(Environment.GetEnvironmentVariable(DemoTenantVariable) ?? "1");
            var ragBuild = await RagBuildAsync();

            Directory.CreateDirectory(directory);

            foreach (var ask in GoldenCorpus.Load().Asks.Where(a => a.Seed is not null && a.Script is not null))
            {
                AskJoobyRateLimiter.Reset();
                var record = await RunAsync(ask, GoldenScriptedClient.Build(ask), "scripted", tenant, DemoUser);

                record.ConversationId.Should().NotBeNull(ask.Id);

                var capture = await GoldenCaptureWriter.CaptureAsync(fx, record.ConversationId!.Value, ask.Seed!,
                    "scripted", ragBuild, ask.Id,
                    "Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. "
                    + "The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. "
                    + $"Captured {DateTime.UtcNow:yyyy-MM-dd} with a documentation corpus that was not up to date. Result: {(record.Passed ? "passed" : "failed: " + string.Join("; ", record.Failures))}.");

                await File.WriteAllTextAsync(Path.Combine(directory, ask.Seed!.Key + ".json"),
                    capture.ToString(Formatting.Indented));
            }
        }

        [FactIfLiveModel]
        public async Task EveryGoldenAskRunsLiveAgainstTheConfiguredModelAndIsRecordedAsync()
        {
            var tenant = int.Parse(Environment.GetEnvironmentVariable(DemoTenantVariable) ?? "0");
            var user = DemoUser;

            if (tenant == 0)
            {
                (tenant, user) = await UserAsync();
            }

            var client = GoldenLiveClient.BuildOrNull()!;
            var embedder = GoldenLiveClient.BuildEmbedderOrNull();
            var exemplarCache = new ExemplarEmbeddingCache();
            var ragBuild = await RagBuildAsync();
            var captureDirectory = Environment.GetEnvironmentVariable(FactIfGoldenCaptureAttribute.Variable);
            var maxTurns = int.Parse(Environment.GetEnvironmentVariable("JubeGoldenMaxLiveTurns") ?? "150");
            var maxTokens = long.Parse(Environment.GetEnvironmentVariable("JubeGoldenMaxLiveTokens") ?? "6000000");
            var only = (Environment.GetEnvironmentVariable("JubeGoldenAskIds") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();

            var results = new GoldenResultsFile
            {
                Mode = "live", RagBuild = ragBuild, Model = GoldenLiveClient.Model,
                RunDate = DateTime.UtcNow.ToString("O")
            };

            var turns = 0;

            foreach (var ask in GoldenCorpus.Load().Asks.Where(a => only.Count == 0 || only.Contains(a.Id)))
            {
                if (turns >= maxTurns || results.Runs.Sum(s => s.InputTokens + s.OutputTokens) >= maxTokens)
                {
                    break;
                }

                turns++;

                var record = await RunAsync(ask, client, "live", tenant, user, embedder, exemplarCache);

                results.Runs.Add(record);

                if (!string.IsNullOrWhiteSpace(captureDirectory) && record.ConversationId is { } conversationId)
                {
                    Directory.CreateDirectory(captureDirectory);

                    var seed = new GoldenSeed { Key = "live." + ask.Id.ToLowerInvariant(), Title = ask.Ask, Area = ask.Area };

                    var capture = await GoldenCaptureWriter.CaptureAsync(fx, conversationId, seed, "live", ragBuild,
                        ask.Id, $"Live: {GoldenLiveClient.Model} through the configured endpoint, real tools against the demonstration data. "
                                + $"Captured {DateTime.UtcNow:yyyy-MM-dd} with a documentation corpus that was not up to date. "
                                + $"Result: {(record.Passed ? "passed" : "failed: " + string.Join("; ", record.Failures))}. "
                                + $"Peak health {record.PeakHealthLevel}, effort {record.PeakHealthEffort}.");

                    await File.WriteAllTextAsync(Path.Combine(captureDirectory, seed.Key + ".json"),
                        capture.ToString(Formatting.Indented));
                }

                Write(results, "live");
            }

            results.Runs.Should().OnlyContain(r => r.Mode == "live");
        }
    }
}
