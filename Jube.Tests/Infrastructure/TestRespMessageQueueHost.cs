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
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Jube.Cache;
using Jube.Cache.Resp.Callback;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using log4net;
using MessagePack;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure
{
    public sealed class TestRespMessageQueueHost : IAsyncDisposable
    {
        private TestRespMessageQueueHost(CacheService cacheService, RespMessageQueueConnection connection)
        {
            CacheService = cacheService;
            Connection = connection;
        }

        public CacheService CacheService { get; }
        public RespMessageQueueConnection Connection { get; }
        public IDatabase Database => CacheService.ConnectionHolder.Database;

        public static TestRespMessageQueueHost Create(ILog? log = null, long maximumLength = 1_000_000,
            TimeSpan? heartbeatInterval = null, TimeSpan? heartbeatExpiry = null, TimeSpan? sweepInterval = null,
            Func<bool>? sweepSuspended = null)
        {
            log ??= TestLog.NoOp;

            var cacheService = new CacheService(Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!,
                () => "Host=127.0.0.1;Port=1;Database=never;Username=never;Password=never;Timeout=1",
                new ConcurrentDictionary<Guid, TaskCompletionSource<Callback>>(), 1000,
                false, false, 0, true, false, false, true, TimeSpan.FromHours(1), false, log);

            var options = new RespMessageQueueOptions
            {
                SerializerOptions = MessagePackSerializerOptions.Standard
                    .WithCompression(MessagePackCompression.Lz4BlockArray),
                MaximumLength = maximumLength,
                HeartbeatInterval = heartbeatInterval ?? TimeSpan.FromSeconds(20),
                HeartbeatExpiry = heartbeatExpiry ?? TimeSpan.FromSeconds(60),
                SweepInterval = sweepInterval ?? TimeSpan.FromHours(1),
                SweepSuspended = sweepSuspended
            };

            return new TestRespMessageQueueHost(cacheService,
                new RespMessageQueueConnection(cacheService.ConnectionHolder, options, log));
        }

        public static RespMessageQueueOwner NewOwner()
        {
            return new RespMessageQueueOwner(Random.Shared.Next(1_000_000, int.MaxValue), Guid.NewGuid());
        }

        public async Task AbandonAsync()
        {
            await CacheService.DisposeAsync().ConfigureAwait(false);
        }

        public async ValueTask DisposeAsync()
        {
            Connection.Dispose();
            await CacheService.DisposeAsync().ConfigureAwait(false);
        }
    }
}
