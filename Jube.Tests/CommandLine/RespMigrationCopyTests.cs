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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.CommandLine
{
    [Trait("Category", "Service")]
    [Collection("RespMigration")]
    public sealed class RespMigrationCopyTests
    {
        private static readonly byte[] binary =
        [
            .. Enumerable.Range(0, 256).Select(s => (byte)s)
                .Concat(new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0xC3 })
        ];

        private static async Task AssertIdenticalAsync(RespMigrationScope scope, IEnumerable<RedisKey> keys)
        {
            foreach (var key in keys)
            {
                var expected = await RespMigrationScope.DescribeAsync(scope.Source, key);
                var actual = await RespMigrationScope.DescribeAsync(scope.Target, key);

                actual.Should().Be(expected, "the key {0} must be identical on the target", key);
            }
        }

        [RespTargetFact]
        public async Task EveryTypeRoundTripsWithBinaryAndEmptyValuesAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.StringSetAsync(scope.Key("string:binary"), binary);
            await scope.Source.StringSetAsync(scope.Key("string:empty"), "");
            await scope.Source.StringSetAsync(scope.Key("string:number"), "42");
            await scope.Source.HashSetAsync(scope.Key("hash"),
            [
                new HashEntry(binary, binary), new HashEntry("empty", ""), new HashEntry("", "empty field name"),
                new HashEntry("plain", "value")
            ]);
            await scope.Source.SetAddAsync(scope.Key("set"), [binary, "", "a", "b"]);
            await scope.Source.SortedSetAddAsync(scope.Key("zset"),
            [
                new SortedSetEntry("a", 0.1 + 0.2), new SortedSetEntry("b", 1e-300), new SortedSetEntry("c", -1e300),
                new SortedSetEntry("d", double.PositiveInfinity), new SortedSetEntry("e", double.NegativeInfinity),
                new SortedSetEntry("f", 123456789.123456789), new SortedSetEntry("g", 0), new SortedSetEntry(binary, 5)
            ]);
            await scope.Source.ListRightPushAsync(scope.Key("list"), ["b", "a", "", binary, "a", "b"]);

            var exit = await scope.CopyAsync();

            exit.Should().Be(0, scope.Output.ToString());
            scope.Output.ToString().Should().Contain("RESP VERIFY PASS");

            var keys = await scope.OwnKeysAsync(scope.Source);
            keys.Should().HaveCount(7);

            await AssertIdenticalAsync(scope, keys);

            ((byte[])(await scope.Target.StringGetAsync(scope.Key("string:binary")))!).Should().Equal(binary);

            var empty = await scope.Target.StringGetAsync(scope.Key("string:empty"));
            empty.IsNull.Should().BeFalse();
            ((byte[])empty!).Should().BeEmpty();

            BitConverter
                .DoubleToInt64Bits((await scope.Target.SortedSetScoreAsync(scope.Key("zset"), "a")).GetValueOrDefault())
                .Should().Be(BitConverter.DoubleToInt64Bits(0.1 + 0.2));
            (await scope.Target.ListRangeAsync(scope.Key("list"))).Select(s => (string?)s)
                .Take(3).Should().Equal("b", "a", "");
        }

        [RespTargetFact]
        public async Task CollectionsLargerThanThePageSizeAreCopiedWholeAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            var hash = Enumerable.Range(0, 1003).Select(s => new HashEntry("f" + s, "v" + s)).ToArray();
            var set = Enumerable.Range(0, 1003).Select(s => (RedisValue)("m" + s)).ToArray();
            var zset = Enumerable.Range(0, 1003).Select(s => new SortedSetEntry("z" + s, s / 7.0)).ToArray();
            var list = Enumerable.Range(0, 1003).Select(s => (RedisValue)("l" + s % 11)).ToArray();

            await scope.Source.HashSetAsync(scope.Key("hash"), hash);
            await scope.Source.SetAddAsync(scope.Key("set"), set);
            await scope.Source.SortedSetAddAsync(scope.Key("zset"), zset);
            await scope.Source.ListRightPushAsync(scope.Key("list"), list);

            var exit = await scope.CopyAsync(o =>
            {
                o.PageSize = 7;
                o.BatchSize = 3;
            });

            exit.Should().Be(0, scope.Output.ToString());

            (await scope.Target.HashLengthAsync(scope.Key("hash"))).Should().Be(1003);
            (await scope.Target.SetLengthAsync(scope.Key("set"))).Should().Be(1003);
            (await scope.Target.SortedSetLengthAsync(scope.Key("zset"))).Should().Be(1003);
            (await scope.Target.ListLengthAsync(scope.Key("list"))).Should().Be(1003);

            await AssertIdenticalAsync(scope, await scope.OwnKeysAsync(scope.Source));
        }

        [RespTargetFact]
        public async Task AStringLargerThanTheStringPageIsCopiedByRangeAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            var large = new byte[5500];
            new Random(7).NextBytes(large);

            await scope.Source.StringSetAsync(scope.Key("large"), large, TimeSpan.FromMinutes(10));

            var exit = await scope.CopyAsync(o => o.StringPageBytes = 1000);

            exit.Should().Be(0, scope.Output.ToString());

            ((byte[])(await scope.Target.StringGetAsync(scope.Key("large")))!).Should().Equal(large);
            (await scope.Target.KeyTimeToLiveAsync(scope.Key("large"))).Should().NotBeNull();
        }

        [RespTargetFact]
        public async Task TimeToLiveIsCarriedAndPersistentKeysStayPersistentAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            var ttl = TimeSpan.FromMinutes(30);

            await scope.Source.StringSetAsync(scope.Key("string:ttl"), "a", ttl);
            await scope.Source.StringSetAsync(scope.Key("string:persistent"), "a");
            await scope.Source.HashSetAsync(scope.Key("hash:ttl"), "f", "v");
            await scope.Source.KeyExpireAsync(scope.Key("hash:ttl"), ttl);
            await scope.Source.HashSetAsync(scope.Key("hash:persistent"), "f", "v");
            await scope.Source.SetAddAsync(scope.Key("set:ttl"), "m");
            await scope.Source.KeyExpireAsync(scope.Key("set:ttl"), ttl);
            await scope.Source.SortedSetAddAsync(scope.Key("zset:ttl"), "m", 1.5);
            await scope.Source.KeyExpireAsync(scope.Key("zset:ttl"), ttl);
            await scope.Source.ListRightPushAsync(scope.Key("list:ttl"), "m");
            await scope.Source.KeyExpireAsync(scope.Key("list:ttl"), ttl);
            await scope.Source.ListRightPushAsync(scope.Key("list:persistent"), "m");

            var exit = await scope.CopyAsync();

            exit.Should().Be(0, scope.Output.ToString());

            foreach (var name in new[] { "string:ttl", "hash:ttl", "set:ttl", "zset:ttl", "list:ttl" })
            {
                var remaining = await scope.Target.KeyTimeToLiveAsync(scope.Key(name));

                remaining.Should().NotBeNull(name);
                remaining!.Value.Should().BeLessThanOrEqualTo(ttl, name);
                remaining.Value.Should().BeGreaterThan(ttl - TimeSpan.FromMinutes(1), name);
            }

            foreach (var name in new[] { "string:persistent", "hash:persistent", "list:persistent" })
            {
                (await scope.Target.KeyTimeToLiveAsync(scope.Key(name))).Should().BeNull(name);
            }
        }

        [RespTargetFact]
        public async Task AKeyThatHasAlreadyExpiredOnTheSourceIsNotCreatedWithoutExpiryAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.StringSetAsync(scope.Key("short"), "a", TimeSpan.FromMilliseconds(150));
            await scope.Source.StringSetAsync(scope.Key("long"), "a", TimeSpan.FromMinutes(5));

            await Task.Delay(400);

            var exit = await scope.CopyAsync();

            exit.Should().Be(0, scope.Output.ToString());

            (await scope.Target.KeyExistsAsync(scope.Key("short"))).Should().BeFalse();
            (await scope.Target.KeyExistsAsync(scope.Key("long"))).Should().BeTrue();
        }

        [RespTargetFact]
        public async Task AKeyOfAnUnsupportedTypeFailsTheRunByNameAndTheOthersAreStillCopiedAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.StringSetAsync(scope.Key("fine"), "a");
            await scope.Source.ExecuteAsync("XADD", scope.Key("the stream"), "*", "field", "value");

            var exit = await scope.CopyAsync();

            exit.Should().NotBe(0);

            var output = scope.Output.ToString();
            output.Should().Contain("UNSUPPORTED key not copied: " + scope.Key("the stream"));
            output.Should().Contain("Stream");
            output.Should().Contain("RESP COPY FAILED");

            (await scope.Target.KeyExistsAsync(scope.Key("fine"))).Should().BeTrue();
            (await scope.Target.KeyExistsAsync(scope.Key("the stream"))).Should().BeFalse();
        }

        [RespTargetFact]
        public async Task ANonEmptyTargetIsRefusedWithTheKeyCountAndNothingIsWrittenAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.StringSetAsync(scope.Key("a"), "source");
            await scope.Target.StringSetAsync(scope.Key("existing"), "target");

            var exit = await scope.CopyAsync();

            exit.Should().NotBe(0);
            scope.Output.ToString().Should().Contain($"database {RespMigrationScope.Database} already holds 1 keys");
            (await scope.Target.KeyExistsAsync(scope.Key("a"))).Should().BeFalse();
            ((string?)await scope.Target.StringGetAsync(scope.Key("existing"))).Should().Be("target");
        }

        [RespTargetFact]
        public async Task OverwriteReplacesAKeyWholeAndNeverMergesAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.HashSetAsync(scope.Key("hash"), [new HashEntry("a", "1")]);
            await scope.Source.SetAddAsync(scope.Key("set"), ["x"]);
            await scope.Source.ListRightPushAsync(scope.Key("list"), ["1", "2"]);
            await scope.Source.StringSetAsync(scope.Key("string"), "source");

            await scope.Target.HashSetAsync(scope.Key("hash"), [new HashEntry("a", "old"), new HashEntry("b", "2")]);
            await scope.Target.SetAddAsync(scope.Key("set"), ["x", "y"]);
            await scope.Target.ListRightPushAsync(scope.Key("list"), ["old", "list", "of", "five", "items"]);
            await scope.Target.SortedSetAddAsync(scope.Key("string"), "wrong type", 1);
            await scope.Target.StringSetAsync(scope.Key("only on target"), "stays");

            var exit = await scope.CopyAsync(o => o.Overwrite = true);

            exit.Should().NotBe(0, "the extra key on the target is reported by the verify that follows");
            scope.Output.ToString().Should().Contain("Only on the target: 1");

            (await scope.Target.HashGetAllAsync(scope.Key("hash"))).Should().HaveCount(1);
            (await scope.Target.SetLengthAsync(scope.Key("set"))).Should().Be(1);
            (await scope.Target.ListLengthAsync(scope.Key("list"))).Should().Be(2);
            ((string?)await scope.Target.StringGetAsync(scope.Key("string"))).Should().Be("source");
            ((string?)await scope.Target.StringGetAsync(scope.Key("only on target"))).Should().Be("stays");
        }

        [RespTargetFact]
        public async Task TheSourceIsOnlyReadAndIsLeftExactlyAsItWasAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.StringSetAsync(scope.Key("string"), "a", TimeSpan.FromMinutes(30));
            await scope.Source.HashSetAsync(scope.Key("hash"), [new HashEntry("a", "1"), new HashEntry("b", "2")]);
            await scope.Source.ListRightPushAsync(scope.Key("list"), ["1", "2", "3"]);

            var before = new List<string>();

            foreach (var key in await scope.OwnKeysAsync(scope.Source))
            {
                // codeql[cs/useless-tostring-call]
                before.Add(key.ToString() + " " + await RespMigrationScope.DescribeAsync(scope.Source, key));
            }

            var exit = await scope.CopyAsync();

            exit.Should().Be(0, scope.Output.ToString());

            var after = new List<string>();

            foreach (var key in await scope.OwnKeysAsync(scope.Source))
            {
                // codeql[cs/useless-tostring-call]
                after.Add(key.ToString() + " " + await RespMigrationScope.DescribeAsync(scope.Source, key));
            }

            after.OrderBy(o => o, StringComparer.Ordinal).Should()
                .Equal(before.OrderBy(o => o, StringComparer.Ordinal));
            (await scope.Source.KeyTimeToLiveAsync(scope.Key("string"))).Should().NotBeNull();
        }

        [RespTargetFact]
        public async Task ASourceAndTargetThatAreTheSameDatabaseAreRefusedAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.StringSetAsync(scope.Key("a"), "a");

            var exit = await scope.CopyAsync(o =>
            {
                o.TargetConnectionString = o.SourceConnectionString;
                o.Overwrite = true;
            });

            exit.Should().NotBe(0);
            scope.Output.ToString().Should().Contain("same server and database");
            ((string?)await scope.Source.StringGetAsync(scope.Key("a"))).Should().Be("a");
        }

        [RespTargetFact]
        public async Task ManyMixedKeysAcrossManyBatchesAreCopiedAndVerifiedAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            for (var i = 0; i < 600; i++)
            {
                if (i % 3 == 0)
                {
                    await scope.Source.StringSetAsync(scope.Key("s" + i), "value" + i, TimeSpan.FromMinutes(20));
                }
                else
                {
                    await scope.Source.StringSetAsync(scope.Key("s" + i), "value" + i);
                }

                await scope.Source.HashSetAsync(scope.Key("h" + i), [new HashEntry("f", i), new HashEntry("g", "x")]);
                await scope.Source.SetAddAsync(scope.Key("t" + i), ["a" + i, "b"]);
                await scope.Source.SortedSetAddAsync(scope.Key("z" + i), "m", i * 1.25);
                await scope.Source.ListRightPushAsync(scope.Key("l" + i), [i, "x", i]);
            }

            var exit = await scope.CopyAsync(o => o.BatchSize = 64);

            exit.Should().Be(0, scope.Output.ToString());

            var keys = await scope.OwnKeysAsync(scope.Source);
            keys.Should().HaveCount(3000);
            (await scope.OwnKeysAsync(scope.Target)).Should().HaveCount(3000);

            await AssertIdenticalAsync(scope, keys);
            scope.Output.ToString().Should().Contain("RESP VERIFY PASS");
        }

        [RespTargetFact]
        public async Task VerificationAfterTheCopyCanBeSwitchedOffAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await scope.Source.StringSetAsync(scope.Key("a"), "a");

            var exit = await scope.CopyWithoutVerifyAsync();

            exit.Should().Be(0, scope.Output.ToString());
            scope.Output.ToString().Should().Contain("verification was switched off");
            scope.Output.ToString().Should().NotContain("RESP VERIFY");
        }

        [RespTargetFact]
        public async Task TheOutputNeverContainsTheConnectionStringsOrAPasswordAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            var exit = await scope.CopyAsync(o =>
            {
                o.SourceConnectionString = "localhost:1,password=ZzSecretOne,connectTimeout=1000,defaultDatabase=9";
            });

            exit.Should().NotBe(0);
            scope.Output.ToString().Should().Contain("Could not connect to the source RESP server")
                .And.NotContain("ZzSecret").And.NotContain("localhost:1,");

            exit = await scope.CopyAsync(o => { o.SourceConnectionString = "not a valid ,, connection string="; });

            exit.Should().NotBe(0);
            scope.Output.ToString().Should().NotContain("not a valid");
        }
    }
}