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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.ResilientRespConnection;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.Transient;
using Polly;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.ResilientRespConnection
{
    [Trait("Category", "Service")]
    public sealed class ResilientRespDatabaseKeyFieldTests : IAsyncLifetime
    {
        private readonly RedisKey key = "KeyFieldTest:" + Guid.NewGuid().ToString("N");
        private ConnectionMultiplexer? multiplexer;

        public async Task InitializeAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable(RespFactAttribute.Variable);

            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                multiplexer = await TransientStep.RetryAsync(() => ConnectionMultiplexer.ConnectAsync(connectionString),
                    TransientFault.Resp);
            }
        }

        public async Task DisposeAsync()
        {
            if (multiplexer == null)
            {
                return;
            }

            await Task.WhenAll(new[] { "a", "b", "c", "bytes" }
                .Select(field => multiplexer.GetDatabase().KeyDeleteAsync($"{key}:{field}")));

            await multiplexer.DisposeAsync();
        }

        private ResilientRespDatabase Database()
        {
            return new ResilientRespDatabase(multiplexer!.GetDatabase(), Policy.NoOpAsync(), Policy.NoOpAsync(),
                () => "unused", TestLog.NoOp, false);
        }

        [RespFact]
        public async Task AFieldIsStoredAsItsOwnStringKeyAndReadBackAsync()
        {
            var database = Database();

            (await database.KeyFieldSetAsync(key, "a", "one")).Should().BeTrue();

            var raw = multiplexer!.GetDatabase();
            (await raw.KeyTypeAsync($"{key}:a")).Should().Be(RedisType.String);
            ((string?)await raw.StringGetAsync($"{key}:a")).Should().Be("one");
            (await raw.KeyExistsAsync(key)).Should().BeFalse();
            ((string?)await database.KeyFieldGetAsync(key, "a")).Should().Be("one");
        }

        [RespFact]
        public async Task ManyFieldsAreReadInTheOrderAskedWithAMissingOneInTheMiddleAsync()
        {
            var database = Database();

            await database.KeyFieldSetAsync(key, "a", "one");
            await database.KeyFieldSetAsync(key, "c", "three");

            var values = await database.KeyFieldGetAsync(key, ["c", "b", "a"]);

            values.Should().HaveCount(3);
            ((string?)values[0]).Should().Be("three");
            values[1].IsNull.Should().BeTrue();
            ((string?)values[2]).Should().Be("one");
        }

        [RespFact]
        public async Task ASetOnlyWhenAbsentDoesNotReplaceAsync()
        {
            var database = Database();

            (await database.KeyFieldSetAsync(key, "a", "first", When.NotExists)).Should().BeTrue();
            (await database.KeyFieldSetAsync(key, "a", "second", When.NotExists)).Should().BeFalse();

            ((string?)await database.KeyFieldGetAsync(key, "a")).Should().Be("first");
        }

        [RespFact]
        public async Task TheLengthIsTheNumberOfBytesStoredAsync()
        {
            var database = Database();
            var bytes = "Żółć\0binary"u8.ToArray();

            await database.KeyFieldSetAsync(key, "bytes", bytes);

            (await database.KeyFieldLengthAsync(key, "bytes")).Should().Be(bytes.Length);
            (await database.KeyFieldLengthAsync(key, "b")).Should().Be(0);
        }

        [RespFact]
        public async Task ADeleteReturnsTheNumberRemovedAndASecondDeleteRemovesNothingAsync()
        {
            var database = Database();

            await database.KeyFieldSetAsync(key, "a", "one");
            await database.KeyFieldSetAsync(key, "c", "three");

            (await database.KeyFieldDeleteAsync(key, ["a", "b", "c"])).Should().Be(2);
            (await database.KeyFieldDeleteAsync(key, ["a", "b", "c"])).Should().Be(0);
            (await database.KeyFieldGetAsync(key, "a")).IsNull.Should().BeTrue();
        }
    }
}
