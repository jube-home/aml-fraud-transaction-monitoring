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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Migrations.Upgrade;
using Jube.Test.Infrastructure;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations.Upgrade
{
    [Trait("Category", "Unit")]
    public sealed class SchemaCurrentWaitTests
    {
        private const long Version = 2026120212000400;

        private readonly ManualUtcTimeProvider clock = new(new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc));

        [Fact]
        public async Task ACurrentSchemaDoesNotWaitOrWarnAsync()
        {
            var log = new TestLog();
            var reader = new ScriptedAppliedMigrationVersionReader(clock, TimeSpan.Zero, _ => true);

            var reached = await new SchemaCurrentWait(reader, clock, log)
                .WaitAsync(Version, TimeSpan.Zero, CancellationToken.None);

            reached.Should().BeTrue();
            reader.Reads.Should().Be(1);
            log.Entries.Should().BeEmpty();
        }

        [Fact]
        public async Task TheWaitEndsWhenVersionInfoReachesTheVersionAndWarnsOnceAMinuteAsync()
        {
            var log = new TestLog();
            Func<long, bool> behind = _ => false;
            var reader = new ScriptedAppliedMigrationVersionReader(clock, TimeSpan.FromSeconds(30),
                behind, behind, behind, behind, behind, v => v == Version);

            var reached = await new SchemaCurrentWait(reader, clock, log)
                .WaitAsync(Version, TimeSpan.Zero, CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(30));

            reached.Should().BeTrue();
            reader.Reads.Should().Be(6);
            log.Entries.Count(e => e.Level == "WARN").Should().Be(3,
                "five reads behind over two and a half minutes warn at the first, after one minute and after two");
            log.Entries[^1].Level.Should().Be("INFO");
        }

        [Fact]
        public async Task AReadFailureKeepsWaitingAsync()
        {
            var reader = new ScriptedAppliedMigrationVersionReader(clock, TimeSpan.Zero,
                _ => throw new NpgsqlException("The server is not up yet."), _ => true);

            var reached = await new SchemaCurrentWait(reader, clock, TestLog.NoOp)
                .WaitAsync(Version, TimeSpan.Zero, CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(30));

            reached.Should().BeTrue();
            reader.Reads.Should().Be(2);
        }

        [Fact]
        public async Task AShutdownStopsTheWaitAsync()
        {
            using var shutdown = new CancellationTokenSource();
            var reader = new ScriptedAppliedMigrationVersionReader(clock, TimeSpan.Zero, _ => false);

            var waiting = new SchemaCurrentWait(reader, clock, TestLog.NoOp)
                .WaitAsync(Version, TimeSpan.FromMilliseconds(10), shutdown.Token);

            await shutdown.CancelAsync();

            (await waiting.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None)).Should().BeFalse();
        }
    }
}