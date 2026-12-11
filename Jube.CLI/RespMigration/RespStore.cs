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

namespace Jube.CLI.RespMigration
{
    using Exceptions;
    using StackExchange.Redis;

    public sealed class RespStore : IAsyncDisposable
    {
        private readonly ConnectionMultiplexer multiplexer;
        private readonly ConnectionMultiplexer? sentinel;

        private RespStore(string label, ConnectionMultiplexer multiplexer, ConnectionMultiplexer? sentinel,
            int databaseNumber, IServer server)
        {
            Label = label;
            this.multiplexer = multiplexer;
            this.sentinel = sentinel;
            DatabaseNumber = databaseNumber;
            Server = server;
        }

        public string Label { get; }

        public int DatabaseNumber { get; }

        public IServer Server { get; }

        public IDatabase Database => multiplexer.GetDatabase(DatabaseNumber);

        public string Endpoint => Server.EndPoint.ToString() ?? "unknown";

        public async ValueTask DisposeAsync()
        {
            await multiplexer.DisposeAsync().ConfigureAwait(false);

            if (sentinel != null)
            {
                await sentinel.DisposeAsync().ConfigureAwait(false);
            }
        }

        public static async Task<RespStore> ConnectAsync(string label, string connectionString)
        {
            ConfigurationOptions options;

            try
            {
                options = ConfigurationOptions.Parse(connectionString);
            }
            catch (ArgumentException)
            {
                throw new RespMigrationException(
                    $"The {label} RESP connection string could not be read as a StackExchange.Redis connection string.");
            }

            options.ClientName ??= "Jube.CLI.RespMigration";
            options.AllowAdmin = false;

            var databaseNumber = options.DefaultDatabase ?? 0;

            ConnectionMultiplexer? multiplexer = null;
            ConnectionMultiplexer? sentinel = null;

            try
            {
                if (string.IsNullOrEmpty(options.ServiceName))
                {
                    options.AbortOnConnectFail = true;
                    multiplexer = await ConnectionMultiplexer.ConnectAsync(options).ConfigureAwait(false);
                }
                else
                {
                    var sentinelOptions = options.Clone();
                    sentinelOptions.AbortOnConnectFail = false;

                    sentinel = await ConnectionMultiplexer.SentinelConnectAsync(sentinelOptions).ConfigureAwait(false);
                    multiplexer = sentinel.GetSentinelMasterConnection(options);
                }

                var servers = multiplexer.GetServers();

                if (servers.Any(a => a.ServerType == ServerType.Cluster))
                {
                    throw new RespMigrationException(
                        $"The {label} RESP server is a cluster. Cluster is not supported by the migration; use a single primary or a Sentinel service name.");
                }

                var server = servers.FirstOrDefault(f => f is { IsConnected: true, IsReplica: false });

                return server == null
                    ? throw new RespMigrationException($"The {label} RESP connection has no connected primary server.")
                    : new RespStore(label, multiplexer, sentinel, databaseNumber, server);
            }
            catch (RedisException ex)
            {
                await DisposeQuietlyAsync(multiplexer).ConfigureAwait(false);
                await DisposeQuietlyAsync(sentinel).ConfigureAwait(false);

                throw new RespMigrationException(
                    $"Could not connect to the {label} RESP server ({ex.GetType().Name}).");
            }
            catch (RespMigrationException)
            {
                await DisposeQuietlyAsync(multiplexer).ConfigureAwait(false);
                await DisposeQuietlyAsync(sentinel).ConfigureAwait(false);

                throw;
            }
        }

        public Task<long> KeyCountAsync()
        {
            return Server.DatabaseSizeAsync(DatabaseNumber);
        }

        public IAsyncEnumerable<RedisKey> KeysAsync(int pageSize)
        {
            return Server.KeysAsync(DatabaseNumber, pageSize: pageSize);
        }

        public async Task<long> PttlAsync(RedisKey key)
        {
            var result = await Database.ExecuteAsync("PTTL", key).ConfigureAwait(false);

            return (long)result;
        }

        private static async Task DisposeQuietlyAsync(ConnectionMultiplexer? connection)
        {
            if (connection != null)
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}
