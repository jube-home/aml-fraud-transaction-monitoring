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
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Migrations.Branches.VueVapor.Helpers.Exceptions;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.Transient;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    public sealed class RespHashFieldMoverTests : IAsyncLifetime
    {
        private const int SeveralPages = RespHashFieldMover.PageSize * 5 / 2;
        private readonly RedisKey key = "MoverTest:" + Guid.NewGuid().ToString("N");
        private ConnectionMultiplexer? multiplexer;

        private static string ConnectionString =>
            Environment.GetEnvironmentVariable(RespFactAttribute.Variable) ?? string.Empty;

        private IDatabase Database => multiplexer!.GetDatabase();

        public async Task InitializeAsync()
        {
            if (!string.IsNullOrWhiteSpace(ConnectionString))
            {
                multiplexer = await TransientStep.RetryAsync(() => ConnectionMultiplexer.ConnectAsync(ConnectionString),
                    TransientFault.Resp);
            }
        }

        public async Task DisposeAsync()
        {
            if (multiplexer == null)
            {
                return;
            }

            await RespHashSnapshot.DeleteAsync(multiplexer, key.ToString());
            await multiplexer.DisposeAsync();
        }

        [RespTheory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(999, 0)]
        [InlineData(1000, 0)]
        [InlineData(1001, 0)]
        [InlineData(9999, 0)]
        [InlineData(10000, 0)]
        [InlineData(10001, 0)]
        [InlineData(25000, 0)]
        [InlineData(5000, 3 * 1024 * 1024)]
        [InlineData(3, 20 * 1024 * 1024)]
        public async Task EveryFieldBecomesAStringWithTheSameBytesAndTheHashIsGoneAsync(int count, int largeBytes)
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key, RespHashSnapshot.Entries(count, largeBytes));

            RespHashFieldMover.Move(Database, key).Should().Be(count);

            await RespHashSnapshot.ShouldHaveMovedAsync(multiplexer!, key, expected);
            RespHashFieldMover.Move(Database, key).Should().Be(0);
            await RespHashSnapshot.ShouldHaveMovedAsync(multiplexer!, key, expected);
        }

        [RespTheory]
        [InlineData("AfterScan", 1)]
        [InlineData("AfterScan", 2)]
        [InlineData("AfterSomeSets", 1)]
        [InlineData("AfterSomeSets", 3)]
        [InlineData("BeforeDelete", 1)]
        [InlineData("BeforeDelete", 3)]
        [InlineData("AfterDelete", 1)]
        [InlineData("AfterDelete", 3)]
        public async Task AMoveInterruptedAtAnyStepLosesNothingAndARerunEndsTheSameAsync(string step, int page)
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key, RespHashSnapshot.Entries(SeveralPages));
            var scans = 0;
            var sets = 0;
            var interrupted = false;

            var database = InterceptingRespDatabase.Wrap(Database, (method, _, proceed) =>
            {
                switch (method)
                {
                    case nameof(IDatabase.HashScan):
                        scans++;
                        sets = 0;

                        return proceed();
                    case nameof(IDatabase.StringSetAsync) when scans == page:
                        sets++;

                        if (step != "AfterScan" && (step != "AfterSomeSets" || sets <= 200))
                        {
                            return proceed();
                        }

                        interrupted = true;

                        throw new InvalidOperationException("Interrupted.");
                    case nameof(IDatabase.HashDelete) when scans == page && step is "BeforeDelete" or "AfterDelete":
                        if (step == "AfterDelete")
                        {
                            proceed();
                        }

                        interrupted = true;

                        throw new InvalidOperationException("Interrupted.");
                    default:
                        return proceed();
                }
            });

            var move = () => RespHashFieldMover.Move(database, key);

            move.Should().Throw<InvalidOperationException>().WithMessage("Interrupted.");
            interrupted.Should().BeTrue();
            await RespHashSnapshot.ShouldHaveLostNothingAsync(Database, key, expected);

            RespHashFieldMover.Move(Database, key);

            await RespHashSnapshot.ShouldHaveMovedAsync(multiplexer!, key, expected);
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AStringThatIsNotConfirmedWrittenKeepsItsWholePageInTheHashAsync(bool faulted)
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key, RespHashSnapshot.Entries(1500));
            var sets = 0;
            var deletes = 0;

            var database = InterceptingRespDatabase.Wrap(Database, (method, _, proceed) =>
            {
                if (method == nameof(IDatabase.HashDelete))
                {
                    deletes++;
                }

                if (method != nameof(IDatabase.StringSetAsync) || ++sets != 700)
                {
                    return proceed();
                }

                return faulted
                    ? Task.FromException<bool>(new RedisServerException("OOM command not allowed"))
                    : Task.FromResult(false);
            });

            var move = () => RespHashFieldMover.Move(database, key);

            move.Should().Throw<Exception>().Which.Should()
                .BeOfType(faulted ? typeof(RedisServerException) : typeof(RespHashFieldMoveException));
            deletes.Should().Be(0);
            (await Database.HashLengthAsync(key)).Should().Be(expected.Count);
            await RespHashSnapshot.ShouldHaveLostNothingAsync(Database, key, expected);
        }

        [RespTheory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ADeleteThatFailsStopsTheMoveWithNothingLostAsync(bool faulted)
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key, RespHashSnapshot.Entries(1500));

            var database = InterceptingRespDatabase.Wrap(Database, (method, _, proceed) =>
            {
                if (method != nameof(IDatabase.HashDelete))
                {
                    return proceed();
                }

                return faulted ? throw new RedisServerException("OOM command not allowed") : 0L;
            });

            var move = () => RespHashFieldMover.Move(database, key);

            move.Should().Throw<Exception>().Which.Should()
                .BeOfType(faulted ? typeof(RedisServerException) : typeof(RespHashFieldMoveException));
            (await Database.HashLengthAsync(key)).Should().Be(expected.Count);
            await RespHashSnapshot.ShouldHaveLostNothingAsync(Database, key, expected);
        }

        [RespAclFact]
        public async Task ASetOrADeleteTheServerRefusesLosesNothingAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable(RespAclFactAttribute.Variable)!;
            await using var administrator = await TransientStep.RetryAsync(
                () => ConnectionMultiplexer.ConnectAsync(connectionString), TransientFault.Resp);

            foreach (var command in new[] { "set", "hdel" })
            {
                var user = $"ZzTestNo{command}";

                await administrator.GetDatabase()
                    .ExecuteAsync("ACL", "SETUSER", user, "on", ">ZzTestPassword", "+@all", $"-{command}");

                var options = ConfigurationOptions.Parse(connectionString);
                options.User = user;
                options.Password = "ZzTestPassword";

                await using var limited = await ConnectionMultiplexer.ConnectAsync(options);
                var expected = await RespHashSnapshot.SeedAsync(administrator.GetDatabase(), key,
                    RespHashSnapshot.Entries(1500));

                // ReSharper disable once AccessToDisposedClosure
                var move = () => RespHashFieldMover.Move(limited.GetDatabase(), key);

                move.Should().Throw<RedisServerException>().WithMessage("*NOPERM*");
                (await administrator.GetDatabase().HashLengthAsync(key)).Should().Be(expected.Count);
                await RespHashSnapshot.ShouldHaveLostNothingAsync(administrator.GetDatabase(), key, expected);

                RespHashFieldMover.Move(administrator.GetDatabase(), key);

                await RespHashSnapshot.ShouldHaveMovedAsync(administrator, key, expected);
                await RespHashSnapshot.DeleteAsync(administrator, key.ToString());
            }
        }

        [RespTheory]
        [InlineData(nameof(IDatabase.StringSetAsync), 1)]
        [InlineData(nameof(IDatabase.StringSetAsync), 1700)]
        [InlineData(nameof(IDatabase.StringSetAsync), 17000)]
        [InlineData(nameof(IDatabase.HashDelete), 2)]
        [InlineData(nameof(IDatabase.HashScan), 2)]
        public async Task AConnectionDroppedMidMoveLosesNothingAndARerunEndsTheSameAsync(string at, int call)
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key, RespHashSnapshot.Entries(SeveralPages));
            var options = ConfigurationOptions.Parse(ConnectionString);
            var endPoint = (DnsEndPoint)options.EndPoints[0];

            using var proxy = new TcpOutageProxy(endPoint.Host, endPoint.Port);

            options.EndPoints.Clear();
            options.EndPoints.Add(IPAddress.Loopback, proxy.Port);
            options.AsyncTimeout = 2000;
            options.SyncTimeout = 2000;

            await using var dropping = await ConnectionMultiplexer.ConnectAsync(options);
            var calls = 0;

            var database = InterceptingRespDatabase.Wrap(dropping.GetDatabase(), (method, _, proceed) =>
            {
                if (method == at && ++calls == call)
                {
                    // ReSharper disable once AccessToDisposedClosure
                    proxy.Cut();
                }

                return proceed();
            });

            var move = () => RespHashFieldMover.Move(database, key);

            move.Should().Throw<Exception>();
            await RespHashSnapshot.ShouldHaveLostNothingAsync(Database, key, expected);

            RespHashFieldMover.Move(Database, key);

            await RespHashSnapshot.ShouldHaveMovedAsync(multiplexer!, key, expected);
        }

        [RespFact]
        public async Task NoPageIsEverLargerThanTheStatedSizeAsync()
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key,
                RespHashSnapshot.Entries(RespHashFieldMover.PageSize * 11 / 2));
            var deletes = new List<int>();
            var setsBetweenDeletes = new List<int>();
            var sets = 0;

            var database = InterceptingRespDatabase.Wrap(Database, (method, arguments, proceed) =>
            {
                switch (method)
                {
                    case nameof(IDatabase.StringSetAsync):
                        sets++;

                        break;
                    case nameof(IDatabase.HashDelete):
                        deletes.Add(((RedisValue[])arguments[1]!).Length);
                        setsBetweenDeletes.Add(sets);
                        sets = 0;

                        break;
                }

                return proceed();
            });

            RespHashFieldMover.Move(database, key).Should().Be(expected.Count);

            deletes.Should().OnlyContain(size => size <= RespHashFieldMover.PageSize);
            deletes.Sum().Should().Be(expected.Count);
            setsBetweenDeletes.Should().Equal(deletes);
        }

        [RespFact]
        public async Task RepeatedFieldsAndEmptyScansDoNotEndOrDisturbTheMoveAsync()
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key, RespHashSnapshot.Entries(2200));
            var scans = 0;
            var deletes = new List<RedisValue[]>();

            var database = InterceptingRespDatabase.Wrap(Database, (method, arguments, proceed) =>
            {
                if (method == nameof(IDatabase.HashDelete))
                {
                    deletes.Add((RedisValue[])arguments[1]!);
                }

                if (method != nameof(IDatabase.HashScan))
                {
                    return proceed();
                }

                if (++scans % 3 != 0)
                {
                    return Array.Empty<HashEntry>();
                }

                return ((IEnumerable<HashEntry>)proceed()!).Take(400).SelectMany(entry => new[] { entry, entry });
            });

            RespHashFieldMover.Move(database, key).Should().Be(expected.Count);

            deletes.Should().OnlyContain(page => page.Length == page.Distinct().Count() &&
                                                 page.Length <= RespHashFieldMover.PageSize);
            await RespHashSnapshot.ShouldHaveMovedAsync(multiplexer!, key, expected);
        }

        [RespFact]
        public async Task FieldNamesThatReadAsTheSameNumberAreStillDifferentFieldsAsync()
        {
            var entries = Enumerable.Range(1, 600)
                .Select(index => new HashEntry($"{new string('0', 26)}e{index:D5}", $"value{index}"))
                .ToArray();
            var expected = await RespHashSnapshot.SeedAsync(Database, key, entries);
            var deletes = new List<int>();

            var database = InterceptingRespDatabase.Wrap(Database, (method, arguments, proceed) =>
            {
                if (method == nameof(IDatabase.HashDelete))
                {
                    deletes.Add(((RedisValue[])arguments[1]!).Length);
                }

                return proceed();
            });

            RespHashFieldMover.Move(database, key).Should().Be(600);

            deletes.Should().Equal(600);
            await RespHashSnapshot.ShouldHaveMovedAsync(multiplexer!, key, expected);
        }

        [RespFact]
        public async Task ScansThatStayEmptyWhileTheHashHoldsFieldsFailTheMoveAsync()
        {
            var expected = await RespHashSnapshot.SeedAsync(Database, key, RespHashSnapshot.Entries(10));
            var scans = 0;

            var database = InterceptingRespDatabase.Wrap(Database, (method, _, proceed) =>
            {
                if (method != nameof(IDatabase.HashScan))
                {
                    return proceed();
                }

                scans++;

                return Array.Empty<HashEntry>();
            });

            var move = () => RespHashFieldMover.Move(database, key);

            move.Should().Throw<RespHashFieldMoveException>();
            scans.Should().Be(RespHashFieldMover.EmptyScansAllowed);
            (await Database.HashLengthAsync(key)).Should().Be(expected.Count);
        }
    }
}