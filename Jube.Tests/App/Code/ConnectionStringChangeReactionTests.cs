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
using FluentAssertions;
using Jube.App.Code;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    public sealed class ConnectionStringChangeReactionTests
    {
        private const string Secret = "Host=secret-host;Database=secret-db;Username=secret-user;Password=secret-pass";

        private static (ConnectionStringChangeReaction Reaction, TestLog Log, int[] Calls) Build(
            Action? clear = null, Action? invalidate = null)
        {
            var log = new TestLog();
            var calls = new int[2];

            var reaction = new ConnectionStringChangeReaction(log, () =>
            {
                calls[0]++;
                clear?.Invoke();
            }, () => { }, () =>
            {
                calls[1]++;
                invalidate?.Invoke();
            });

            return (reaction, log, calls);
        }

        [Theory]
        [InlineData("ConnectionString")]
        [InlineData("ReportConnectionString")]
        public void EitherPostgresConnectionStringKeyClearsThePoolsAndInvalidatesTheSchemaSnapshotsOnce(string key)
        {
            var (reaction, _, calls) = Build();

            reaction.OnChanged([key, "WaitFirstResponder"]);

            calls.Should().Equal(1, 1);
        }

        [Fact]
        public void BothKeysInOneChangeReactOnceNotTwice()
        {
            var (reaction, _, calls) = Build();

            reaction.OnChanged(["ConnectionString", "ReportConnectionString"]);

            calls.Should().Equal(1, 1);
        }

        [Theory]
        [InlineData("RespConnectionString")]
        [InlineData("MigrationConnectionString")]
        [InlineData("PurgeConnectionString")]
        [InlineData("WaitFirstResponder")]
        public void AnyOtherKeyDoesNothing(string key)
        {
            var (reaction, log, calls) = Build();

            reaction.OnChanged([key]);

            calls.Should().Equal(0, 0);
            log.Entries.Should().BeEmpty();
        }

        [Fact]
        public void TheLogLineNamesTheKeysAndNeverAValue()
        {
            var (reaction, log, _) = Build();

            reaction.OnChanged(["ConnectionString", "ReportConnectionString"]);

            var line = log.Entries.Should().ContainSingle().Which;
            line.Level.Should().Be("INFO");
            line.Message.Should().Contain("ConnectionString").And.Contain("ReportConnectionString");
            line.Message.Should().NotContain("secret").And.NotContain("Password").And.NotContain("Host=");
        }

        [Fact]
        public void AThrowingPoolClearIsLoggedAndTheInvalidationStillRuns()
        {
            var (reaction, log, calls) = Build(() => throw new InvalidOperationException("pool clear failed"));

            reaction.OnChanged(["ConnectionString"]);

            calls.Should().Equal(1, 1);
            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Exception != null);
        }

        [Fact]
        public void AThrowingReactionDoesNotBreakApplyAndTheNewValueIsStillPublished()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = "Host=original;Database=a"
            });

            var (reaction, log, calls) = Build(() => throw new InvalidOperationException("pool clear failed"),
                () => throw new InvalidOperationException("invalidate failed"));

            environment.Changed += reaction.OnChanged;

            var changed = environment.Apply(new Dictionary<string, string> { ["ConnectionString"] = Secret });

            changed.Should().Contain("ConnectionString");
            environment.AppSettings("ConnectionString").Should().Be(Secret);
            calls.Should().Equal(1, 1);
            log.Entries.Count(c => c.Level == "ERROR").Should().Be(2);
        }

        [Fact]
        public void ApplyingAnUnrelatedOverrideThroughARealEnvironmentDoesNotReact()
        {
            var environment = TestDynamicEnvironment.Create();
            var (reaction, _, calls) = Build();

            environment.Changed += reaction.OnChanged;

            environment.Apply(new Dictionary<string, string> { ["WaitFirstResponder"] = "4321" })
                .Should().Contain("WaitFirstResponder");

            calls.Should().Equal(0, 0);
        }

        [Fact]
        public void ApplyingAConnectionStringOverrideThroughARealEnvironmentReactsOnce()
        {
            var environment = TestDynamicEnvironment.Create();
            var (reaction, _, calls) = Build();

            environment.Changed += reaction.OnChanged;

            environment.Apply(new Dictionary<string, string> { ["ConnectionString"] = Secret });
            environment.Apply(new Dictionary<string, string> { ["ConnectionString"] = Secret });

            calls.Should().Equal(1, 1);
        }

        [Fact]
        public void TheConsumedKeysAreExactlyTheTwoPostgresConnectionStrings()
        {
            ConnectionStringChangeReaction.ConsumedKeys.Should()
                .BeEquivalentTo("ConnectionString", "ReportConnectionString");
        }
    }
}
