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
using Jube.Cryptography;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyBenchmarkJobTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly BenchmarkLimits limits = new(300, 6000000, 3, 400000, 40, 300, 60, 3, 20, 20, 0.8);

        private static readonly ModelProfileKeyStore
            keys = new(() => "a-server-secret-of-sufficient-length-0123456789");

        private readonly string prefix = $"{DatabaseFixture.Prefix}Jb{Guid.NewGuid():N}"[..26];
        private readonly List<long> instances = [];
        private int profileId;
        private Guid profileGuid;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var profile = await new AskJoobyModelProfileRepository(dbContext, "test").InsertAsync(
                new AskJoobyModelProfile
                {
                    Name = prefix, Endpoint = "https://models.invalid:8443/v1", Model = "a-model",
                    ThinkingDialectId = 1, ThinkingEffort = 1, MemoryTierId = 3, ThirdParty = 1, Active = 1,
                    InputPricePerMillion = 1, OutputPricePerMillion = 2
                });

            profileId = profile.Id;
            profileGuid = profile.Guid;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobyBenchmarkProbeResult.Where(w => instances.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkAskResult.Where(w => instances.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => instances.Contains(w.Id)).DeleteAsync();
            await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId).DeleteAsync();
        }

        private async Task<long> PendingAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var instance = await new AskJoobyBenchmarkInstanceRepository(dbContext).InsertAsync(
                new AskJoobyBenchmarkInstance
                {
                    AskJoobyModelProfileId = profileId, KindId = 1, Model = "a-model", EndpointHost = "models.invalid",
                    ThinkingDialectId = 1, Repeats = 1, AreaIds = string.Empty, AskIds = string.Empty, MaxAsks = 1,
                    MaxTokens = 1, EgressConfirmedUser = "u", EgressConfirmedDate = DateTime.UtcNow
                }, "u");

            instances.Add(instance.Id);

            return instance.Id;
        }

        private AskJoobyBenchmarkJob Job(Func<AskJoobyBenchmarkInstance, string?, IChatClient>? factory)
        {
            var services = new BenchmarkRunServices(fx.ConnectionString, TestLog.NoOp,
                TestDynamicEnvironment.Create(), localizers, new NullServiceChangeBus(), null, null, limits);

            return new AskJoobyBenchmarkJob(services, keys, factory);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public async Task ANodeShuttingDownMidRunHandsTheRunBackToTheQueueAsync(short kind)
        {
            var id = await PendingAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id)
                    .Set(s => s.KindId, kind)
                    .Set(s => s.CreatedUser, "Administrator")
                    .Set(s => s.MaxAsks, 1)
                    .Set(s => s.MaxTokens, 1000000L)
                    .UpdateAsync();
            }

            using var node = new CancellationTokenSource();
            var client = new ShutdownClient(node);

            // ReSharper disable once AccessToDisposedClosure
            var act = () => Job((_, _) => client).RunAsync(id, "test-node", node.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();

            var instance = await ReloadAsync(id);

            instance.StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Pending);
        }

        [Fact]
        public async Task AResumedRunKeepsWhatItRecordedAndRepeatsNothingAsync()
        {
            var id = await PendingAsync();

            await using var dbContext = fx.GetDbContext();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id)
                .Set(s => s.KindId, (short)1).Set(s => s.CreatedUser, "Administrator").UpdateAsync();

            using var node = new CancellationTokenSource();
            var client = new ShutdownClient(node);

            // ReSharper disable once AccessToDisposedClosure
            var first = () => Job((_, _) => client).RunAsync(id, "test-node", node.Token);
            await first.Should().ThrowAsync<OperationCanceledException>();

            await dbContext.InsertAsync(new AskJoobyBenchmarkProbeResult
            {
                AskJoobyBenchmarkInstanceId = id, ProbeId = 1, OutcomeId = 1, CreatedDate = DateTime.UtcNow
            }, token: CancellationToken.None);

            using var second = new CancellationTokenSource();
            var resumed = new ShutdownClient(second);

            // ReSharper disable once AccessToDisposedClosure
            var again = () => Job((_, _) => resumed).RunAsync(id, "test-node", second.Token);
            await again.Should().ThrowAsync<OperationCanceledException>();

            var rows = await dbContext.AskJoobyBenchmarkProbeResult
                .Where(w => w.AskJoobyBenchmarkInstanceId == id && w.ProbeId == 1).CountAsync(CancellationToken.None);

            rows.Should().Be(1);
        }

        [Fact]
        public async Task AResumedBenchmarkCountsTheErrorsItAlreadyRecordedTowardsTheStopAsync()
        {
            var id = await PendingAsync();

            await using var dbContext = fx.GetDbContext();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id)
                .Set(s => s.KindId, (short)2).Set(s => s.CreatedUser, "Administrator")
                .Set(s => s.MaxAsks, 10).Set(s => s.MaxTokens, 1000000L).UpdateAsync();

            var results = new AskJoobyBenchmarkAskResultRepository(dbContext);

            for (var ask = 1; ask <= limits.ConsecutiveErrorStop; ask++)
            {
                await results.InsertAsync(new AskJoobyBenchmarkAskResult
                {
                    AskJoobyBenchmarkInstanceId = id, AskId = $"recorded-{ask}", CapabilityId = "recorded",
                    Repeat = 1, ErrorKindId = 1
                });
            }

            using var node = new CancellationTokenSource();
            var client = new ShutdownClient(node);

            // ReSharper disable once AccessToDisposedClosure
            await Job((_, _) => client).RunAsync(id, "test-node", node.Token);

            var instance = await ReloadAsync(id);

            instance.StopCauseId.Should().Be((short)AskJoobyBenchmarkStopCause.EndpointUnavailable);
            instance.AsksDone.Should().Be(limits.ConsecutiveErrorStop);
            (await results.CountByInstanceAsync(id, CancellationToken.None)).Should().Be(limits.ConsecutiveErrorStop);
        }

        [Fact]
        public async Task AResumedBenchmarkReadsEveryRecordedAskBeyondThePageCapAsync()
        {
            var id = await PendingAsync();

            await using var dbContext = fx.GetDbContext();
            await dbContext.BulkCopyAsync(Enumerable.Range(1, 2001).Select(ask => new AskJoobyBenchmarkAskResult
            {
                AskJoobyBenchmarkInstanceId = id, AskId = $"recorded-{ask}", CapabilityId = "recorded", Repeat = 1,
                CreatedDate = DateTime.UtcNow
            }));

            var recorded = await new AskJoobyBenchmarkAskResultRepository(dbContext).GetAllByInstanceAsync(id);

            recorded.Should().HaveCount(2001);
        }

        [Fact]
        public async Task ABenchmarkResumedAfterAnUpgradeFailsRatherThanMixingBuildsAsync()
        {
            var id = await PendingAsync();

            await using var dbContext = fx.GetDbContext();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id)
                .Set(s => s.KindId, (short)2).Set(s => s.CreatedUser, "Administrator").UpdateAsync();

            using var node = new CancellationTokenSource();
            var client = new ShutdownClient(node);

            // ReSharper disable once AccessToDisposedClosure
            var first = () => Job((_, _) => client).RunAsync(id, "test-node", node.Token);
            await first.Should().ThrowAsync<OperationCanceledException>();

            await dbContext.InsertAsync(new AskJoobyBenchmarkAskResult
            {
                AskJoobyBenchmarkInstanceId = id, AskId = "recorded", CapabilityId = "recorded", Repeat = 1,
                CreatedDate = DateTime.UtcNow
            });

            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id)
                .Set(s => s.RagBuild, "rag-earlier").UpdateAsync();

            await Job((_, _) => client).RunAsync(id, "test-node", CancellationToken.None);

            var instance = await ReloadAsync(id);

            instance.StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Failed);
            instance.ErrorCodeId.Should().Be((short)AskJoobyBenchmarkError.BuildChanged);
        }

        private async Task<AskJoobyBenchmarkInstance> ReloadAsync(long id)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.AskJoobyBenchmarkInstance.FirstAsync(f => f.Id == id);
        }

        [Fact]
        public async Task ARunThatIsNotPendingIsNotClaimedAsync()
        {
            var id = await PendingAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == id)
                    .Set(s => s.StatusId, (short)AskJoobyBenchmarkStatus.Running).UpdateAsync();
            }

            (await Job(null).RunAsync(id, "node", CancellationToken.None)).Should().BeFalse();
            (await ReloadAsync(id)).StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Running);
        }

        [Fact]
        public async Task AKeyThatCannotBeOpenedFailsTheRunWithKeyUnreadableAsync()
        {
            var id = await PendingAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId)
                    .Set(s => s.ProtectedApiKey, "not-a-protected-key").UpdateAsync();
            }

            (await Job(null).RunAsync(id, "node", CancellationToken.None)).Should().BeTrue();

            var instance = await ReloadAsync(id);

            instance.StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Failed);
            instance.ErrorCodeId.Should().Be((short)AskJoobyBenchmarkError.KeyUnreadable);
        }

        [Fact]
        public async Task AProfileWhoseKeyOpensIsHandedToTheClientFactoryAndTheRunReachesATerminalStateAsync()
        {
            var id = await PendingAsync();
            string? seenKey = null;

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId)
                    .Set(s => s.ProtectedApiKey, keys.Protect("the-candidate-key", profileGuid)).UpdateAsync();
            }

            await Job((_, key) =>
            {
                seenKey = key;

                return new UnreachableClient();
            }).RunAsync(id, "node", CancellationToken.None);

            seenKey.Should().Be("the-candidate-key");

            var instance = await ReloadAsync(id);

            instance.StatusId.Should().NotBe((short)AskJoobyBenchmarkStatus.Running)
                .And.NotBe((short)AskJoobyBenchmarkStatus.Pending);
            instance.CompletedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task ADeletedProfileFailsTheRunWithProfileDeletedAsync()
        {
            var id = await PendingAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId)
                    .Set(s => s.Deleted, 1).UpdateAsync();
            }

            await Job(null).RunAsync(id, "node", CancellationToken.None);

            var instance = await ReloadAsync(id);

            instance.StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Failed);
            instance.ErrorCodeId.Should().Be((short)AskJoobyBenchmarkError.ProfileDeleted);
        }
    }
}