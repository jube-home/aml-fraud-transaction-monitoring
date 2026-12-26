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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.Cache.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    public sealed class RespConnectionStringChangeReactionTests
    {
        private const string Secret = "secret-host:1234,password=secret-pass,defaultDatabase=1";

        private static (RespConnectionStringChangeReaction Reaction, TestLog Log, List<string> Targets) Build(
            Func<string> current, Queue<RespReconnectOutcome>? outcomes = null, Exception? throws = null,
            int maxAttempts = 3)
        {
            var log = new TestLog();
            var targets = new List<string>();

            var reaction = new RespConnectionStringChangeReaction(log, current, (target, _) =>
            {
                lock (targets)
                {
                    targets.Add(target);
                }

                return throws != null
                    ? throw throws
                    : Task.FromResult(outcomes is { Count: > 0 } ? outcomes.Dequeue() : RespReconnectOutcome.Switched);
            }, TimeSpan.Zero, maxAttempts);

            return (reaction, log, targets);
        }

        [Theory]
        [InlineData("ConnectionString")]
        [InlineData("ReportConnectionString")]
        [InlineData("WaitFirstResponder")]
        [InlineData("RespMessagePackCompression")]
        public async Task AnyOtherKeyDoesNothingAsync(string key)
        {
            var (reaction, log, targets) = Build(() => Secret);

            reaction.OnChanged([key]);
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            targets.Should().BeEmpty();
            log.Entries.Should().BeEmpty();
        }

        [Theory]
        [InlineData("RespConnectionString")]
        [InlineData("RedisConnectionString")]
        public async Task TheCurrentNameOrTheLegacyNameReconnectsToTheCurrentValueAsync(string key)
        {
            var (reaction, _, targets) = Build(() => Secret);

            reaction.OnChanged([key, "WaitFirstResponder"]);
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            targets.Should().Equal(Secret);
        }

        [Fact]
        public async Task TheLogLineNamesTheKeyAndNeverAValueAsync()
        {
            var (reaction, log, _) = Build(() => Secret);

            reaction.OnChanged(["RespConnectionString"]);
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            var line = log.Entries.Should().ContainSingle().Which;
            line.Level.Should().Be("INFO");
            line.Message.Should().Contain("RespConnectionString");
            line.Message.Should().NotContain("secret").And.NotContain("password").And.NotContain("1234");
        }

        [Fact]
        public async Task AFailedReconnectIsRetriedUntilItSucceedsAsync()
        {
            var (reaction, log, targets) = Build(() => Secret,
                new Queue<RespReconnectOutcome>([
                    RespReconnectOutcome.Failed, RespReconnectOutcome.Failed,
                    RespReconnectOutcome.Switched
                ]), maxAttempts: 5);

            reaction.OnChanged(["RespConnectionString"]);
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            targets.Should().HaveCount(3);
            log.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task ARetryThatNeverSucceedsStopsAtTheLimitAndLogsOneErrorWithNoValueAsync()
        {
            var (reaction, log, targets) = Build(() => Secret,
                new Queue<RespReconnectOutcome>(Enumerable.Repeat(RespReconnectOutcome.Failed, 10)));

            reaction.OnChanged(["RespConnectionString"]);
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            targets.Should().HaveCount(3);

            var error = log.Entries.Should().ContainSingle(e => e.Level == "ERROR").Which;
            error.Message.Should().NotContain("secret").And.NotContain("password");
        }

        [Fact]
        public async Task ARetryStopsWhenTheSettingHasMovedOnAsync()
        {
            var value = Secret;
            var targets = new List<string>();

            var reaction = new RespConnectionStringChangeReaction(new TestLog(), () => value, (target, _) =>
            {
                targets.Add(target);
                value = "another-host:1234";

                return Task.FromResult(RespReconnectOutcome.Failed);
            }, TimeSpan.Zero, 5);

            reaction.OnChanged(["RespConnectionString"]);
            await reaction.Pending;

            targets.Should().Equal(Secret);
        }

        [Fact]
        public async Task AThrowingReconnectIsLoggedAndNotLostAsync()
        {
            var (reaction, log, _) = Build(() => Secret, throws: new InvalidOperationException("boom"));

            reaction.OnChanged(["RespConnectionString"]);
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            reaction.Pending.IsFaulted.Should().BeFalse();
            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Exception != null);
        }

        [Fact]
        public async Task AThrowingReconnectDoesNotBreakApplyAndTheNewValueIsStillPublishedAsync()
        {
            var environment = TestDynamicEnvironment.Create();
            var (reaction, log, targets) = Build(() => environment.AppSettings("RespConnectionString"),
                throws: new InvalidOperationException("boom"));

            environment.Changed += reaction.OnChanged;

            var changed = environment.Apply(new Dictionary<string, string> { ["RespConnectionString"] = Secret });
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            changed.Should().Contain("RespConnectionString");
            environment.AppSettings("RespConnectionString").Should().Be(Secret);
            targets.Should().Equal(Secret);
            log.Entries.Should().Contain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task ApplyingTheSameOverrideTwiceReactsOnceAsync()
        {
            var environment = TestDynamicEnvironment.Create();
            var (reaction, _, targets) = Build(() => environment.AppSettings("RespConnectionString"));

            environment.Changed += reaction.OnChanged;

            environment.Apply(new Dictionary<string, string> { ["RespConnectionString"] = Secret });
#pragma warning disable VSTHRD003
            await reaction.Pending;
            environment.Apply(new Dictionary<string, string> { ["RespConnectionString"] = Secret });
            await reaction.Pending;
#pragma warning restore VSTHRD003

            targets.Should().Equal(Secret);
        }

        [Fact]
        public async Task ApplyingAnUnrelatedOverrideThroughARealEnvironmentDoesNotReactAsync()
        {
            var environment = TestDynamicEnvironment.Create();
            var (reaction, _, targets) = Build(() => environment.AppSettings("RespConnectionString"));

            environment.Changed += reaction.OnChanged;

            environment.Apply(new Dictionary<string, string> { ["WaitFirstResponder"] = "4321" })
                .Should().Contain("WaitFirstResponder");
#pragma warning disable VSTHRD003
            await reaction.Pending;
#pragma warning restore VSTHRD003

            targets.Should().BeEmpty();
        }

        [Fact]
        public async Task DisposingTheReactionCancelsAPendingRetryAsync()
        {
            var calls = 0;
            var log = new TestLog();

            var reaction = new RespConnectionStringChangeReaction(log, () => Secret, (_, _) =>
            {
                // ReSharper disable once AccessToModifiedClosure
                Interlocked.Increment(ref calls);

                return Task.FromResult(RespReconnectOutcome.Failed);
            }, TimeSpan.FromHours(1), 5);

            using (reaction)
            {
                reaction.OnChanged(["RespConnectionString"]);

                while (Volatile.Read(ref calls) == 0)
                {
                    await Task.Delay(10, CancellationToken.None);
                }
            }

            await reaction.Pending.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            calls.Should().Be(1);
        }
    }
}