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

namespace Jube.ResilientRespConnection
{
    using Interfaces;
    using log4net;
    using Polly;
    using StackExchange.Redis;

    public class ResilientRespConnection : IDisposable
    {
        private static readonly IAsyncPolicy noOpPolicy = Policy.NoOpAsync();

        private readonly Func<string> connectionString;
        private readonly bool hsetOffload;
        private readonly RespConnectionHolder? holder;
        private readonly ILog log;
        private readonly IConnectionMultiplexer? multiplexer;

        public ResilientRespConnection(
            IConnectionMultiplexer multiplexer,
            Func<string> connectionString,
            bool hsetOffload,
            ILog log)
        {
            this.multiplexer = multiplexer ?? throw new ArgumentNullException(nameof(multiplexer));
            this.connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            this.hsetOffload = hsetOffload;
            this.log = log;
        }

        public ResilientRespConnection(
            RespConnectionHolder holder,
            Func<string> connectionString,
            bool hsetOffload,
            ILog log)
        {
            this.holder = holder ?? throw new ArgumentNullException(nameof(holder));
            this.connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            this.hsetOffload = hsetOffload;
            this.log = log;
        }

        public void Dispose()
        {
            multiplexer?.Dispose();
            GC.SuppressFinalize(this);
        }

        public IHybridResilientRespDatabase GetDatabase(int db = -1)
        {
            if (holder != null && db == -1)
            {
                return new ResilientRespDatabase(() => holder.Database, noOpPolicy, noOpPolicy, connectionString,
                    log, hsetOffload);
            }

            if (holder != null)
            {
                return new ResilientRespDatabase(() => holder.Current.Multiplexer.GetDatabase(db), noOpPolicy,
                    noOpPolicy, connectionString, log, hsetOffload);
            }

            return new ResilientRespDatabase(multiplexer!.GetDatabase(db), noOpPolicy, noOpPolicy,
                connectionString, log, hsetOffload);
        }
    }
}