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
using System.Threading.Tasks;
using Jube.CLI.RespMigration;
using Jube.CLI.RespMigration.Models;
using Jube.Test.Infrastructure.Transient;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure
{
    public sealed class RespMigrationScope : IAsyncDisposable
    {
        public const int Database = 9;
        public const string PrefixRoot = "ZzRespMigrate:";

        private readonly ConnectionMultiplexer source;
        private readonly ConnectionMultiplexer target;

        private RespMigrationScope(ConnectionMultiplexer source, ConnectionMultiplexer target, string sourceString,
            string targetString)
        {
            this.source = source;
            this.target = target;
            SourceConnectionString = sourceString;
            TargetConnectionString = targetString;
            Source = source.GetDatabase(Database);
            Target = target.GetDatabase(Database);
        }

        public string Prefix { get; } = PrefixRoot + Guid.NewGuid().ToString("N") + ":";

        public string SourceConnectionString { get; }

        public string TargetConnectionString { get; }

        public IDatabase Source { get; }

        public IDatabase Target { get; }

        public StringWriter Output { get; } = new();

        public async ValueTask DisposeAsync()
        {
            await RemoveOwnKeysAsync(source);
            await RemoveOwnKeysAsync(target);

            await source.DisposeAsync();
            await target.DisposeAsync();
        }

        public static async Task<RespMigrationScope> CreateAsync()
        {
            var sourceString = WithDatabase(Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!);
            var targetString = WithDatabase(Environment.GetEnvironmentVariable(RespTargetFactAttribute.Variable)!);

            var sourceMultiplexer = await TransientStep.RetryAsync(
                () => ConnectionMultiplexer.ConnectAsync(sourceString), TransientFault.Resp);
            var targetMultiplexer = await TransientStep.RetryAsync(
                () => ConnectionMultiplexer.ConnectAsync(targetString), TransientFault.Resp);

            await RemoveOwnKeysAsync(sourceMultiplexer);
            await RemoveOwnKeysAsync(targetMultiplexer);

            return new RespMigrationScope(sourceMultiplexer, targetMultiplexer, sourceString, targetString);
        }

        public RespMigrationOptions Options(Action<RespMigrationOptions>? configure = null)
        {
            var options = new RespMigrationOptions
            {
                SourceConnectionString = SourceConnectionString,
                TargetConnectionString = TargetConnectionString,
                BatchSize = 50,
                PageSize = 20,
                ProgressSeconds = 1
            };

            configure?.Invoke(options);

            return options;
        }

        public string Key(string name)
        {
            return Prefix + name;
        }

        public Task<int> CopyAsync(Action<RespMigrationOptions>? configure = null)
        {
            return RespCopyCommand.ExecuteAsync(Options(configure), Output);
        }

        public Task<int> VerifyAsync(Action<RespMigrationOptions>? configure = null)
        {
            return RespVerifyCommand.ExecuteAsync(Options(configure), Output);
        }

        public Task<int> CopyWithoutVerifyAsync(Action<RespMigrationOptions>? configure = null)
        {
            return CopyAsync(o =>
            {
                o.VerifyAfterCopy = false;
                configure?.Invoke(o);
            });
        }

        public async Task<List<RedisKey>> OwnKeysAsync(IDatabase database)
        {
            var server = (database.Multiplexer == source ? source : target).GetServers()
                .First(f => f is { IsConnected: true, IsReplica: false });

            var keys = new List<RedisKey>();

            await foreach (var key in server.KeysAsync(Database, Prefix + "*"))
            {
                keys.Add(key);
            }

            return keys;
        }

        public static async Task<string> DescribeAsync(IDatabase database, RedisKey key)
        {
            var type = await database.KeyTypeAsync(key);

            static string B(RedisValue value)
            {
                return Convert.ToBase64String((byte[]?)value ?? []);
            }

            switch (type)
            {
                case RedisType.String:
                    return "string " + B(await database.StringGetAsync(key));
                case RedisType.Hash:
                    var entries = await database.HashGetAllAsync(key);

                    return "hash " + string.Join(",",
                        entries.Select(s => B(s.Name) + "=" + B(s.Value)).OrderBy(o => o, StringComparer.Ordinal));
                case RedisType.Set:
                    var members = await database.SetMembersAsync(key);

                    return "set " + string.Join(",", members.Select(B).OrderBy(o => o, StringComparer.Ordinal));
                case RedisType.SortedSet:
                    var scored = await database.SortedSetRangeByRankWithScoresAsync(key);

                    return "zset " + string.Join(",",
                        scored.Select(s => B(s.Element) + "@" + BitConverter.DoubleToInt64Bits(s.Score)));
                case RedisType.List:
                    var items = await database.ListRangeAsync(key);

                    return "list " + string.Join(",", items.Select(B));
                case RedisType.None:
                case RedisType.Stream:
                case RedisType.Unknown:
                default:
                    return type.ToString();
            }
        }

        private static string WithDatabase(string connectionString)
        {
            var options = ConfigurationOptions.Parse(connectionString);
            options.DefaultDatabase = Database;

            return options.ToString(true);
        }

        private static async Task RemoveOwnKeysAsync(ConnectionMultiplexer multiplexer)
        {
            var server = multiplexer.GetServers().First(f => f is { IsConnected: true, IsReplica: false });
            var database = multiplexer.GetDatabase(Database);

            await foreach (var key in server.KeysAsync(Database, PrefixRoot + "*"))
            {
                await database.KeyDeleteAsync(key);
            }
        }
    }
}