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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FirstResponderFamilyTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string node = $"{DatabaseFixture.Prefix}Node{Guid.NewGuid():N}";
        private readonly DateTime from = DateTime.UtcNow.AddDays(-2).AddMinutes(-Random.Shared.Next(0, 600));

        private FirstResponderWindow Window => new(from, from.AddMinutes(15));

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.EntityAnalysisModelProcessingCounter.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.OpenTelemetryMetric.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.HttpProcessingCounter.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.RespConnectionMultiplexerMetric.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.PostgresMetric.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.UploadScanEvent.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.RespMessageQueuePerformanceCounter.Where(w => w.Instance == node).DeleteAsync();
        }

        private async Task<List<FirstResponderObservation>> MineAsync(string source)
        {
            await using var dbContext = fx.GetDbContext();

            var observations = await FirstResponderCatalogue.Sources.Single(s => s.Name == source)
                .ObserveAsync(dbContext, Window);

            return [.. observations.Where(w => w.Subject != null && w.Subject.Contains(node))];
        }

        public static TheoryData<string> Sources()
        {
            var data = new TheoryData<string>();

            foreach (var source in FirstResponderCatalogue.Sources)
            {
                data.Add(source.Name);
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(Sources))]
        public async Task EveryFamilyReadsTheSchemaForAWindowThatEndsNowAndForOneInThePastAsync(string source)
        {
            await using var dbContext = fx.GetDbContext();
            var checks = FirstResponderCatalogue.Sources.Single(s => s.Name == source);
            var now = DateTime.UtcNow;

            var current = await checks.ObserveAsync(dbContext, new FirstResponderWindow(now.AddMinutes(-15), now));
            var past = await checks.ObserveAsync(dbContext, Window);

            var keys = checks.Checks.Select(s => s.Key).ToList();

            current.Concat(past).Select(s => s.CheckKey).Except(keys).Should().BeEmpty();
            current.Concat(past).Where(w => !double.IsFinite(w.Value)).Should().BeEmpty();
        }

        [Fact]
        public async Task TheShareOfInvocationsPastTheImplicitTimeoutAndTheSlowestAreReducedPerModelOnANodeAsync()
        {
            var model = Guid.NewGuid();

            await using (var dbContext = fx.GetDbContext())
            {
                foreach (var (minute, implicitInvokes, timeouts, maximum) in new[]
                             { (1, 60, 3, 400000L), (2, 40, 7, 1500000L) })
                {
                    await dbContext.InsertAsync(new Data.Poco.EntityAnalysisModelProcessingCounter
                    {
                        Instance = node, EntityAnalysisModelGuid = model, CreatedDate = from.AddMinutes(minute),
                        ModelInvoke = implicitInvokes, ImplicitAsyncInvoke = implicitInvokes,
                        ImplicitAsyncTimeout = timeouts, ImplicitAsyncFaultedAfterTimeout = 0,
                        MaxResponseTimeMicroseconds = maximum, ModelTotalResponseTime = implicitInvokes * 100000L
                    });
                }
            }

            var mine = (await MineAsync("Engine")).ToDictionary(o => o.CheckKey);

            mine["Engine.ImplicitAsyncTimeoutShare"].Value.Should().Be(10);
            mine["Engine.ImplicitAsyncTimeoutShare"].Subject.Should().Be($"{node} / {model}");
            mine["Engine.MaximumResponseMilliseconds"].Value.Should().Be(1500);
            mine["Engine.MeanResponseMilliseconds"].Value.Should().Be(100);
            mine["Engine.ImplicitAsyncFaultedAfterTimeout"].Value.Should().Be(0);
        }

        [Fact]
        public async Task TheWebServersOwnRequestTimeIsReducedPerRouteAndItsQueuedConnectionsPerNodeAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                foreach (var (minute, name, tags, count, sum, max) in new[]
                         {
                             (1, "http.server.request.duration",
                                 "http.request.method=POST,http.response.status_code=200,http.route=/api/Invoke/EntityAnalysisModel/{guid},url.scheme=http",
                                 80L, 8d, 0.3d),
                             (2, "http.server.request.duration",
                                 "http.request.method=POST,http.response.status_code=500,http.route=/api/Invoke/EntityAnalysisModel/{guid},url.scheme=http",
                                 20L, 12d, 1.7d),
                             (2, "http.server.request.duration",
                                 "http.request.method=GET,http.response.status_code=200,http.route=/api/Ready,url.scheme=http",
                                 15L, 0.3d, 0.05d),
                             (1, "http.server.request.duration",
                                 "http.request.method=GET,http.response.status_code=200,http.route=/api/ServiceChange/Stream,url.scheme=http",
                                 30L, 4000d, 300d),
                             (1, "http.server.request.duration",
                                 "http.request.method=POST,http.response.status_code=200,http.route=/api/AskJoobyConversation/{id:int}/SendMessage,url.scheme=http",
                                 25L, 900d, 45d),
                             (2, "http.server.request.duration",
                                 "http.request.method=GET,http.response.status_code=500,http.route=/api/ServiceChange/Stream,url.scheme=http",
                                 50L, 4000d, 300d),
                             (2, "http.server.request.duration",
                                 "http.request.method=GET,http.response.status_code=200,http.route=/api/Watcher/StreamSettings,url.scheme=http",
                                 20L, 40d, 3d),
                             (1, "kestrel.queued_connections", "network.transport=tcp", 1L, 0d, 2d),
                             (2, "kestrel.queued_connections", "network.transport=tcp", 1L, 0d, 9d)
                         })
                {
                    await dbContext.InsertAsync(new Data.Poco.OpenTelemetryMetric
                    {
                        Instance = node, CreatedDate = from.AddMinutes(minute), OccurredDate = from.AddMinutes(minute),
                        MetricName = name, InstrumentType = "Histogram", Tags = tags, Count = count, Sum = sum,
                        Min = 0, Max = max
                    });
                }
            }

            var mine = await MineAsync("Http");
            var invoke = $"{node} / /api/Invoke/EntityAnalysisModel/{{guid}}";

            Value(mine, "Http.ServerRequestSecondsMaximum", invoke).Should().Be(1.7);
            Value(mine, "Http.ServerRequestSecondsMean", invoke).Should().BeApproximately(0.2, 0.0001);
            Value(mine, "Http.ServerErrorShare", invoke).Should().Be(20);
            Value(mine, "Http.ServerRequestSecondsMaximum", $"{node} / /api/Ready").Should().Be(0.05);
            Value(mine, "Http.KestrelQueuedConnectionsMaximum", node).Should().Be(9);

            mine.Should().NotContain(o => o.CheckKey == "Http.ServerRequestSecondsMean"
                                          && o.Subject == $"{node} / /api/Ready");

            var stream = $"{node} / /api/ServiceChange/Stream";
            var message = $"{node} / /api/AskJoobyConversation/{{id:int}}/SendMessage";

            mine.Should().NotContain(o => (o.CheckKey == "Http.ServerRequestSecondsMaximum"
                                           || o.CheckKey == "Http.ServerRequestSecondsMean")
                                          && (o.Subject == stream || o.Subject == message));
            Value(mine, "Http.ServerErrorShare", stream).Should().Be(62.5);
            Value(mine, "Http.ServerRequestSecondsMean", $"{node} / /api/Watcher/StreamSettings").Should().Be(2);
        }

        [Fact]
        public async Task ANodeDisconnectedFromTheCacheAndDeadlocksInTheDatabaseAreReducedFromStateAndCountersAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                foreach (var (minute, connected, failures, deadlocks) in new[]
                             { (1, true, 4L, 10L), (2, false, 6L, 13L) })
                {
                    await dbContext.InsertAsync(new Data.Poco.RespConnectionMultiplexerMetric
                    {
                        Instance = node, CreatedDate = from.AddMinutes(minute), IsConnected = connected,
                        TotalOutstanding = 3, ConnectionFailedCount = failures, InternalErrorCount = 0
                    });

                    await dbContext.InsertAsync(new Data.Poco.PostgresMetric
                    {
                        Instance = node, CreatedDate = from.AddMinutes(minute), Deadlocks = deadlocks,
                        WaitingBackends = minute, LongestRunningQuerySeconds = 2, CacheHitRatioPercent = 99.5,
                        TransactionsCommitted = 1000 * minute, TransactionsRolledBack = 0
                    });
                }
            }

            var resp = (await MineAsync("Resp")).ToDictionary(o => o.CheckKey);
            var postgres = (await MineAsync("Postgres")).ToDictionary(o => o.CheckKey);

            resp["Resp.Connected"].Value.Should().Be(0);
            resp["Resp.ConnectionFailures"].Value.Should().Be(2);
            resp["Resp.OutstandingMaximum"].Value.Should().Be(3);
            postgres["Postgres.Deadlocks"].Value.Should().Be(3);
            postgres["Postgres.WaitingBackendsMaximum"].Value.Should().Be(2);
            postgres["Postgres.CacheHitRatioPercent"].Value.Should().Be(99.5);
            postgres["Postgres.RollbackShare"].Value.Should().Be(0);
        }

        [Fact]
        public async Task AScannerThatDidNotAnswerAndRefusedUploadsAreCountedPerNodeAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                var repository = new Data.Repository.UploadScanEventRepository(dbContext);

                foreach (var (source, outcome) in new[] { (11, 4), (1, 4), (1, 6), (2, 2), (3, 3), (4, 2) })
                {
                    await repository.InsertAsync(new Data.Poco.UploadScanEvent
                    {
                        Guid = Guid.NewGuid(), CreatedDate = from.AddMinutes(1), SourceId = (short)source,
                        OutcomeId = (short)outcome, ProviderId = 1, DurationMilliseconds = 1, Instance = node
                    });
                }
            }

            var mine = (await MineAsync("Security")).ToDictionary(o => o.CheckKey);

            mine["Security.UploadScannerUnreachable"].Value.Should().Be(1);
            mine["Security.UploadsRefusedUnscanned"].Value.Should().Be(2);
            mine["Security.UploadsRefusedInfected"].Value.Should().Be(3);
        }

        [Fact]
        public async Task ADeepStalledOrFailingMessageQueueIsReportedPerTenantModelAndQueueAsync()
        {
            var tenant = Random.Shared.Next(1_000_000, int.MaxValue);

            await using (var dbContext = fx.GetDbContext())
            {
                foreach (var (minute, depth) in new[] { (1, 5L), (2, 12000L) })
                {
                    await dbContext.InsertAsync(new Data.Poco.RespMessageQueuePerformanceCounter
                    {
                        Instance = node, TenantRegistryId = tenant, EntityAnalysisModelId = 3, QueueId = 1,
                        CreatedDate = from.AddMinutes(minute), Depth = depth, Enqueued = depth, Processed = 0,
                        Requeued = 2, DeadLettered = 1
                    });
                }
            }

            var subject = $"tenant {tenant} / model 3 / Archive";
            var all = await RespMessageQueueObservationsAsync();
            var mine = all.Where(w => w.Subject == subject).ToDictionary(o => o.CheckKey, o => o.Value);

            mine["RespMessageQueues.Depth"].Should().Be(12000);
            mine["RespMessageQueues.Requeued"].Should().Be(4);
            mine["RespMessageQueues.DeadLettered"].Should().Be(2);
            mine["RespMessageQueues.Stalled"].Should().Be(12000);
        }

        private async Task<IReadOnlyList<FirstResponderObservation>> RespMessageQueueObservationsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            return await FirstResponderCatalogue.Sources.Single(s => s.Name == "RespMessageQueues")
                .ObserveAsync(dbContext, Window);
        }

        private static double Value(IEnumerable<FirstResponderObservation> observations, string key, string subject)
        {
            return observations.Single(s => s.CheckKey == key && s.Subject == subject).Value;
        }
    }
}