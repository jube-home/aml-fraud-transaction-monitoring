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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Service.EnvironmentSettingRefresh;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Engine
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class RespConnectionStringSwitchEngineTests : IAsyncLifetime
    {
        private const string User = "ZzTestRespSwitchUser";
        private const int Database = 1;
        private readonly List<Guid> archiveGuids = [];
        private readonly string connectionA = ModelScaffold.ConnectionString;
        private readonly string instance = "ZzTestRespSwitch" + Guid.NewGuid().ToString("N");
        private ConnectionMultiplexer serverA = null!;
        private ConnectionMultiplexer serverB = null!;
        private PlatformHoldRowLock? rowLock;

        private static string TargetConnectionString =>
            Environment.GetEnvironmentVariable(RespTargetFactAttribute.Variable) ?? string.Empty;

        public async Task InitializeAsync()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();

            if (string.IsNullOrWhiteSpace(TargetConnectionString)
                || string.IsNullOrWhiteSpace(ModelEngineHost.RespConnectionString))
            {
                return;
            }

            rowLock = await PlatformHoldRowLock.EnterAsync(connectionA);

            serverA = await ConnectionMultiplexer.ConnectAsync(
                ModelEngineHost.RespConnectionString + ",allowAdmin=true");
            serverB = await ConnectionMultiplexer.ConnectAsync(TargetConnectionString + ",allowAdmin=true");

            await serverB.GetServer(serverB.GetEndPoints()[0]).FlushDatabaseAsync(Database);
        }

        public async Task DisposeAsync()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();

            if (rowLock == null)
            {
                return;
            }

            NpgsqlConnection.ClearAllPools();

            await serverB.GetServer(serverB.GetEndPoints()[0]).FlushDatabaseAsync(Database);

            await using (var a = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionA, TestLog.NoOp))
            {
                await ArchiveKeySeed.CleanupAsync(a, archiveGuids: archiveGuids);

                await a.PlatformHoldNode.Where(w => w.Instance == instance).DeleteAsync();
                await a.EnvironmentSettingVersion.Where(w => w.Instance == instance).DeleteAsync();
                await a.EnvironmentSetting.Where(w => w.Instance == instance).DeleteAsync();

                await a.ExecuteAsync(
                    "update \"EntityAnalysisModelSynchronisationNodeStatusEntry\" set \"Deleted\" = 1, " +
                    "\"DeletedDate\" = now() at time zone 'utc', \"DeletedUser\" = 'ZzTest' " +
                    "where \"Instance\" = @instance and \"Deleted\" = 0",
                    new DataParameter("instance", Dns.GetHostName()));
            }

            await serverA.DisposeAsync();
            await serverB.DisposeAsync();
            await rowLock.DisposeAsync();
        }

        private static async Task WaitUntilAsync(Func<Task<bool>> condition, string because, int seconds = 90)
        {
            var deadline = DateTime.UtcNow.AddSeconds(seconds);

            while (!await condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Gave up waiting for: " + because);
                }

                await Task.Delay(100, CancellationToken.None);
            }
        }

        private static async Task<long> ArchiveRowsAsync(string connectionString, IReadOnlyCollection<Guid> guids)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "select count(*) from \"Archive\" where \"EntityAnalysisModelInstanceEntryGuid\" = any(@guids)",
                connection);
            command.Parameters.AddWithValue("guids", guids.ToArray());

            return (long)(await command.ExecuteScalarAsync())!;
        }

        private static async Task<long> DeadLettersAsync(string connectionString, Guid modelGuid)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

            return await dbContext.RespMessageQueueDeadLetter
                .Where(w => w.EntityAnalysisModelGuid == modelGuid).LongCountAsync();
        }

        private static async Task DeleteDeadLettersAsync(string connectionString, Guid modelGuid)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

            await dbContext.RespMessageQueueDeadLetter.Where(w => w.EntityAnalysisModelGuid == modelGuid)
                .DeleteAsync();
        }

        private static async Task SetHoldAsync(string connectionString, bool held)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
            var repository = new PlatformHoldRepository(dbContext);
            var current = await repository.GetAsync();

            await repository.SetAsync(held, held ? "ZzTest RESP connection string switch" : null, current.Version,
                User);
        }

        private async Task<InvokeResponse> InvokeAccountAsync(ModelInvokeHost api, ModelScaffold scaffold,
            string account, string label)
        {
            var response = await api.InvokeAsync(scaffold, Payloads.Example()
                .With("TxnId", $"{instance}-{label}")
                .With("AccountId", account));

            response.Status.Should().Be(200, response.Body);
            archiveGuids.Add(Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!));

            return response;
        }

        private static double Number(InvokeResponse response, params string[] path)
        {
            return response.Find(path)!.Value.GetDouble();
        }

        [RespTargetFact]
        public async Task ARunningEngineMovesToANewRespServerWithItsHistoryAndNoRestartAsync()
        {
            await using var scaffold = await ModelScaffold.CreateAsync();
            await using var host = await ModelEngineHost.StartAsync();

            await ModelSync.SyncAsync(host, scaffold);

            await using var api = await ModelInvokeHost.StartAsync(host);

            var cache = host.Engine.Context.Services.CacheService;
            cache.OldConnectionGrace = TimeSpan.Zero;

            var reaction = RespConnectionStringChangeReaction.Attach(host.Environment, cache, host.Log);

            var monitor = new PlatformHoldMonitor(host.Environment, host.Log,
                host.Engine.Context.Services.BackgroundJobs);

            var refresh = new DynamicEnvironmentRefreshService(host.Environment, host.Log, null!);
            var account = $"{instance}-account";
            var before = cache.ConnectionHolder.Current;

            InvokeResponse last = null!;

            for (var i = 0; i < 3; i++)
            {
                last = await InvokeAccountAsync(api, scaffold, account, $"before-{i}");
            }

            Number(last, "TtlCounter", "TtlCounterAll").Should().Be(3);
            var volumeBefore = Number(last, "Abstraction", "ResponseCodeEqual0Volume");

            await WaitUntilAsync(async () => await ArchiveRowsAsync(connectionA, archiveGuids) == archiveGuids.Count,
                "the first transactions to be archived");

            await SetHoldAsync(connectionA, true);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue();

            await WaitUntilAsync(async () =>
            {
                await monitor.PollOnceAsync(instance);

                return monitor.Build(1, true).Quiesced;
            }, "the held engine to quiesce");

            var listKey = RespMessageQueueKeys.List(
                new RespMessageQueueOwner(scaffold.TenantRegistryId, scaffold.ModelGuid), RespMessageQueueName.Archive);
            var processingKey = RespMessageQueueKeys.Processing(listKey, Guid.NewGuid(), Guid.NewGuid());
            var messageId = Guid.NewGuid().ToString("N");
            var queuedBeforeTheSwitch = serverA.GetDatabase(Database);

            await queuedBeforeTheSwitch.StringSetAsync(RespMessageQueueKeys.Body(listKey, messageId),
                new byte[] { 0xc1 });
            await queuedBeforeTheSwitch.ListRightPushAsync(processingKey, messageId);
            await queuedBeforeTheSwitch.SetAddAsync(RespMessageQueueKeys.ProcessingSet, processingKey);

            var copied = await RespKeyCopier.CopyAsync(serverA, serverB, Database);

            copied.Should().BeGreaterThan(0);

            await refresh.RefreshOnceAsync(instance);

            await using (var a = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionA, host.Log))
            {
                await new EnvironmentSettingRepository(a).SetOverrideAsync(instance, "RespConnectionString",
                    TargetConnectionString, false, null, User);
            }

            await refresh.RefreshOnceAsync(instance);
            await reaction.Pending;

            host.Environment.AppSettings("RespConnectionString").Should().Be(TargetConnectionString);
            cache.ConnectionHolder.Current.Should().NotBeSameAs(before, "the reconnect swapped the holder");
            cache.ConnectionMultiplexer.GetEndPoints()[0].ToString().Should()
                .Be(serverB.GetEndPoints()[0].ToString());

            var parked = api.InvokeAsync(scaffold, Payloads.Example()
                .With("TxnId", $"{instance}-parked")
                .With("AccountId", account));

            await WaitUntilAsync(() => Task.FromResult(PlatformHoldGate.ParkedUnder("Invoke") >= 1),
                "an invocation to park at the gate");

            parked.IsCompleted.Should().BeFalse("a held request waits");

            await SetHoldAsync(connectionA, false);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeFalse();

            var resumed = await parked.WaitAsync(TimeSpan.FromSeconds(60));

            resumed.Status.Should().Be(200, resumed.Body);
            var resumedGuid = Guid.Parse(resumed.String("EntityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(resumedGuid);

            Number(resumed, "TtlCounter", "TtlCounterAll").Should().Be(4,
                "the counter continues from the three transactions copied from the first server");
            Number(resumed, "Abstraction", "ResponseCodeEqual0Volume").Should()
                .BeApproximately(volumeBefore * 4 / 3, 0.01);

            var newDatabase = serverB.GetDatabase(Database);
            var oldDatabase = serverA.GetDatabase(Database);
            var entryKey = $"{scaffold.TenantRegistryId}:{scaffold.ModelGuid:N}:{resumedGuid:N}";

            (await newDatabase.KeyExistsAsync($"InvokeIdempotencyResponse:{entryKey}")).Should().BeTrue(
                "the transaction after the switch wrote to the new server");
            (await oldDatabase.KeyExistsAsync($"InvokeIdempotencyResponse:{entryKey}")).Should().BeFalse(
                "and nothing was written to the old one");
            (await newDatabase.KeyExistsAsync($"PayloadJournal:{entryKey}")).Should().BeTrue();
            (await oldDatabase.KeyExistsAsync($"PayloadJournal:{entryKey}")).Should().BeFalse();

            await WaitUntilAsync(async () => await ArchiveRowsAsync(connectionA, archiveGuids) == archiveGuids.Count,
                "the transaction after the switch to be archived");

            await WaitUntilAsync(async () => await DeadLettersAsync(connectionA, scaffold.ModelGuid) == 1,
                "a message queued before the switch to be consumed after it");

            (await newDatabase.KeyExistsAsync(RespMessageQueueKeys.Body(listKey, messageId))).Should().BeFalse(
                "it was consumed on the new server");
            (await oldDatabase.KeyExistsAsync(RespMessageQueueKeys.Body(listKey, messageId))).Should().BeTrue(
                "and not on the old one");

            await DeleteDeadLettersAsync(connectionA, scaffold.ModelGuid);

            var token = await api.InvokeAsync(scaffold, Payloads.Example()
                .With("TxnId", $"{instance}-callback")
                .With("AccountId", account), async: true);

            token.Status.Should().Be(200, token.Body);
            var callbackGuid = Guid.Parse(token.String("entityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(callbackGuid);

            var callback = await api.SendAsync("GET",
                $"/api/Invoke/EntityAnalysisModel/Callback/{callbackGuid}?timeout=20000", scaffold.UserName);

            callback.Status.Should().Be(200, callback.Body);
            callback.String("EntityInstanceEntryId").Should().Be($"{instance}-callback");

            var foreignGuid = Guid.NewGuid();

            await serverB.GetSubscriber().PublishAsync(
                RedisChannel.Literal(
                    $"CallbackSet:foreign-host:{Guid.NewGuid():N}:{foreignGuid:N}:{scaffold.TenantRegistryId}"),
                "{}"u8.ToArray());

            await WaitUntilAsync(
                () => Task.FromResult(cache.CacheCallbackPublishSubscribe.Callbacks.ContainsKey(foreignGuid)),
                "a callback published by another node on the new server to arrive");

            var apiKeyEvent = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            cache.CacheUserRegistryApiKeyRepository.OnCaseUserRegistryApiKeySetEvent +=
                (_, args) => apiKeyEvent.TrySetResult(args.ApiKeyHash);

            await serverB.GetSubscriber().PublishAsync(
                RedisChannel.Literal("UserRegistryApiKeySet:foreign-host"), "ZzHashFromAnotherNode");

            (await apiKeyEvent.Task.WaitAsync(TimeSpan.FromSeconds(30))).Should().Be("ZzHashFromAnotherNode");

            reaction.Dispose();
        }
    }
}