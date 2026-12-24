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

using System.Net;
using Jube.Cache.Observability;
using Jube.Cache.Resp.CacheUserState.Events;
using Jube.ResilientRespConnection;
using Jube.ResilientRespConnection.Interfaces;
using log4net;
using StackExchange.Redis;

namespace Jube.Cache.Resp.CacheUserState
{
    public class CacheUserStateRepository
    {
        private readonly ILog log;
        private readonly IHybridResilientRespDatabase resilientRespResilientRespDatabase;

        public CacheUserStateRepository(RespConnectionHolder connectionHolder,
            IHybridResilientRespDatabase resilientRespResilientRespDatabase,
            ILog log)
        {
            ArgumentNullException.ThrowIfNull(connectionHolder);

            this.resilientRespResilientRespDatabase = resilientRespResilientRespDatabase;
            this.log = log;

            connectionHolder.Subscribe(RedisChannel.Pattern("UserStateChanged:*"),
                (_, value) => HandleChangedMessage(value));
        }

        internal CacheUserStateRepository(IHybridResilientRespDatabase resilientRespResilientRespDatabase, ILog log)
        {
            this.resilientRespResilientRespDatabase = resilientRespResilientRespDatabase;
            this.log = log;
        }

        public event EventHandler<UserStateChangedEventArguments> OnUserStateChangedEvent;

        public Task PublishChangedAsync(string userName)
        {
            return CacheDiagnostics.RecordAsync("CacheUserStateRepository.PublishChangedAsync", async () =>
            {
                try
                {
                    await resilientRespResilientRespDatabase.PublishAsync(
                        RedisChannel.Pattern($"UserStateChanged:{Dns.GetHostName()}"),
                        new RedisValue(userName ?? string.Empty));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");
                }
            });
        }

        internal void HandleChangedMessage(RedisValue value)
        {
            var userName = value.IsNullOrEmpty ? null : (string)value;

            OnUserStateChangedEvent?.Invoke(this, new UserStateChangedEventArguments { UserName = userName });
        }
    }
}