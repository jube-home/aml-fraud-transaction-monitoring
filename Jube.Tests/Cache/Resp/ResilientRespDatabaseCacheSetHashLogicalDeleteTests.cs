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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.ResilientRespConnection;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Polly;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Cache.Resp
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ResilientRespDatabaseCacheSetHashLogicalDeleteTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string key = "LogicalDelete:" + Guid.NewGuid().ToString("N");
        private IConnectionMultiplexer? multiplexer;

        public async Task InitializeAsync()
        {
            multiplexer = await ConnectionMultiplexer.ConnectAsync("localhost:1,abortConnect=false,connectTimeout=100");
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync("DELETE FROM \"CacheSetHash\" WHERE \"Key\" = @k",
                new DataParameter("k", key));
            multiplexer?.Dispose();
        }

        private ResilientRespDatabase Database() =>
            new(multiplexer!.GetDatabase(), Policy.NoOpAsync(), Policy.NoOpAsync(),
                () => fx.ApplicationConnectionString,
                TestLog.NoOp, true);

        [Fact]
        public async Task WithTheOffloadOnAKeyFieldIsARowAndNoRespKeyIsUsedAsync()
        {
            var database = Database();

            (await database.KeyFieldSetAsync(key, "a", "one", When.NotExists)).Should().BeTrue();
            (await database.KeyFieldSetAsync(key, "a", "other", When.NotExists)).Should().BeFalse();
            await database.KeyFieldSetAsync(key, "c", "three");

            var values = await database.KeyFieldGetAsync(key, ["c", "b", "a"]);

            ((string?)values[0]).Should().Be("three");
            values[1].IsNull.Should().BeTrue();
            ((string?)values[2]).Should().Be("one");
            ((string?)await database.KeyFieldGetAsync(key, "a")).Should().Be("one");
            (await database.KeyFieldLengthAsync(key, "c")).Should().Be(5);

            await using (var dbContext = fx.GetDbContext())
            {
                var fields = await dbContext.QueryToListAsync<string>(
                    "SELECT \"Field\" FROM \"CacheSetHash\" WHERE \"Key\" = @k ORDER BY \"Field\"",
                    new DataParameter("k", key));
                fields.Should().Equal("a", "c");
            }

            (await database.KeyFieldDeleteAsync(key, ["a", "b", "c"])).Should().Be(2);
            (await database.KeyFieldDeleteAsync(key, ["a", "b", "c"])).Should().Be(0);
        }

        [Fact]
        public async Task DeletingAHashFieldIsLogicalAndSettingItAgainRevivesItAsync()
        {
            var database = Database();

            await database.HashSetAsync(key, "a", "one");
            await database.HashSetAsync(key, "b", "two");
            await database.HashIncrementAsync(key, "n", 5L);
            (await database.HashLengthAsync(key)).Should().Be(3);

            (await database.HashDeleteAsync(key, "a")).Should().BeTrue();
            (await database.HashDeleteAsync(key, "a")).Should().BeFalse("a deleted field is already gone");
            (await database.HashDeleteAsync(key, ["b", "n", "missing"])).Should().Be(2);

            (await database.HashGetAsync(key, "a")).HasValue.Should().BeFalse();
            (await database.HashLengthAsync(key)).Should().Be(0);

            await using (var dbContext = fx.GetDbContext())
            {
                var rows = await dbContext.QueryToListAsync<int>(
                    "SELECT \"Deleted\"::int FROM \"CacheSetHash\" WHERE \"Key\" = @k",
                    new DataParameter("k", key));
                rows.Should().HaveCount(3).And.OnlyContain(d => d == 1, "the rows are kept and marked, not removed");
            }

            (await database.HashSetAsync(key, "a", "again", When.NotExists)).Should()
                .BeTrue("a deleted field is free to be set");
            ((string?)await database.HashGetAsync(key, "a")).Should().Be("again");
            (await database.HashIncrementAsync(key, "n", 2L)).Should().Be(2, "the count restarts from nothing");
            (await database.HashLengthAsync(key)).Should().Be(2);
        }
    }
}