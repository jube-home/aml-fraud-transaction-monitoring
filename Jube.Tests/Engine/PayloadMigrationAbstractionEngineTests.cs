/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Migrations.Branches.VueVapor;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Engine
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PayloadMigrationAbstractionEngineTests
    {
        private static async Task<InvokeResponse> InvokeAsync(ModelInvokeHost api, ModelScaffold scaffold,
            string account, int number)
        {
            var response = await api.InvokeAsync(scaffold, Payloads.Example()
                .With("TxnId", $"{account}-{number}")
                .With("AccountId", account));

            response.Status.Should().Be(200, response.Body);

            return response;
        }

        private static double Volume(InvokeResponse response)
        {
            return response.Find("Abstraction", "ResponseCodeEqual0Volume")!.Value.GetDouble();
        }

        [RespFact]
        public async Task APayloadCachedBeforeTheMoveIsCountedByAnAbstractionRuleAfterItAsync()
        {
            await using var scaffold = await ModelScaffold.CreateAsync();
            await using var host = await ModelEngineHost.StartAsync();

            await ModelSync.SyncAsync(host, scaffold);

            await using var api = await ModelInvokeHost.StartAsync(host);

            var cache = host.Engine.Context.Services.CacheService;
            var database = cache.ConnectionMultiplexer.GetDatabase();
            var server = cache.ConnectionMultiplexer.GetServer(cache.ConnectionMultiplexer.GetEndPoints()[0]);
            var account = "ZzTestPayloadMove" + Guid.NewGuid().ToString("N");
            var keyPayload = $"Payload:{scaffold.TenantRegistryId}:{scaffold.ModelGuid:N}";
            var guids = new List<RedisValue>();

            InvokeResponse last = null!;

            for (var i = 0; i < 3; i++)
            {
                last = await InvokeAsync(api, scaffold, account, i);
                guids.Add(Guid.Parse(last.String("EntityAnalysisModelInstanceEntryGuid")!).ToString("N"));
            }

            var volumeOfThree = Volume(last);
            volumeOfThree.Should().BePositive();

            var moved = 0;

            await foreach (var key in server.KeysAsync(database.Database, $"{keyPayload}:*"))
            {
                await database.HashSetAsync(keyPayload, key.ToString()[(keyPayload.Length + 1)..],
                    await database.StringGetAsync(key));
                await database.KeyDeleteAsync(key);
                moved++;
            }

            moved.Should().Be(3);
            cache.CachePayloadRepository.ClearLocalCache();

            (await cache.CachePayloadRepository.GetPayloadBatchAsync(scaffold.TenantRegistryId, scaffold.ModelGuid,
                guids, Guid.NewGuid())).Should().BeEmpty("the new build does not read the old hash");

            new MovePayloadHashFieldsToTopLevelKeys(cache, host.Environment, host.Log).Up();
            cache.CachePayloadRepository.ClearLocalCache();

            var after = await InvokeAsync(api, scaffold, account, 3);

            Volume(after).Should().BeApproximately(volumeOfThree / 3 * 4, 0.001);
            (await database.KeyExistsAsync(keyPayload)).Should().BeFalse();
        }
    }
}
