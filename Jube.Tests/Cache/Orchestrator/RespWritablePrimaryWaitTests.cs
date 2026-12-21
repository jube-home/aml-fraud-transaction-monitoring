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
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.Observability.RespHighAvailability;
using Jube.Test.Security.PenTest;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RespWritablePrimaryWaitTests
    {
        private static readonly TimeSpan brief = TimeSpan.FromMilliseconds(1);
        private int writes;
        private int reconfigures;

        private RespWritablePrimaryWait Wait(Func<int, Task> write, TestLog log, TimeSpan? logInterval = null,
            TimeSpan? attemptTimeout = null)
        {
            return new RespWritablePrimaryWait(_ => write(Interlocked.Increment(ref writes)), _ =>
            {
                Interlocked.Increment(ref reconfigures);

                return Task.CompletedTask;
            }, log, brief, logInterval ?? TimeSpan.FromHours(1), attemptTimeout);
        }

        [Fact]
        public async Task AWritableStoreIsNotWaitedForAndNothingIsLoggedAsync()
        {
            var log = new TestLog();

            await Wait(_ => Task.CompletedTask, log).WaitAsync(CancellationToken.None);

            writes.Should().Be(1);
            reconfigures.Should().Be(1);
            log.Entries.Should().BeEmpty();
        }

        [Fact]
        public async Task StartUpIsHeldUntilAWriteSucceedsAndTheTopologyIsReadAgainMeanwhileAsync()
        {
            var log = new TestLog();

            await Wait(attempt => attempt < 10
                ? Task.FromException(new InvalidOperationException("secret"))
                : Task.CompletedTask, log).WaitAsync(CancellationToken.None);

            writes.Should().Be(10);
            reconfigures.Should().Be(3);
            log.Entries.Select(entry => entry.Message).Should().HaveCount(2)
                .And.OnlyContain(message => !message.Contains("secret"));
        }

        [Fact]
        public async Task TheWaitingWarningSaysWhyAndHowASingleInstanceTurnsTheOrchestratorOffAsync()
        {
            var log = new TestLog();

            await Wait(attempt => attempt < 4
                    ? Task.FromException(new InvalidOperationException())
                    : Task.CompletedTask, log, TimeSpan.Zero)
                .WaitAsync(CancellationToken.None);

            log.Entries.Select(entry => entry.Message).Where(message => message.Contains("is waiting")).Should()
                .HaveCount(3).And.OnlyContain(message =>
                    message.Contains("It waits because EnableRespOrchestrator is True") &&
                    message.Contains("For a single-instance deployment set EnableRespOrchestrator to False."));
        }

        [Fact]
        public async Task TheWaitIsLoggedAgainEveryIntervalAsync()
        {
            var log = new TestLog();

            await Wait(attempt => attempt < 4
                    ? Task.FromException(new InvalidOperationException())
                    : Task.CompletedTask, log, TimeSpan.Zero)
                .WaitAsync(CancellationToken.None);

            log.Entries.Should().HaveCount(4);
        }

        [Fact]
        public async Task AWriteThatNeverReturnsIsGivenUpAndTriedAgainAsync()
        {
            await Wait(attempt => attempt == 1 ? new TaskCompletionSource().Task : Task.CompletedTask,
                    new TestLog(), attemptTimeout: TimeSpan.FromMilliseconds(20))
                .WaitAsync(CancellationToken.None);

            writes.Should().Be(2);
        }

        [Fact]
        public async Task CancellationEndsTheWaitWithoutLettingStartUpContinueAsync()
        {
            using var stopping = new CancellationTokenSource();
            var wait = Wait(attempt =>
            {
                if (attempt == 3)
                {
#pragma warning disable AsyncFixer02
#pragma warning disable VSTHRD103
                    // ReSharper disable once AccessToDisposedClosure
                    stopping.Cancel();
#pragma warning restore VSTHRD103
#pragma warning restore AsyncFixer02
                }

                return Task.FromException(new InvalidOperationException());
            }, new TestLog());

            // ReSharper disable once AccessToDisposedClosure
            var act = () => wait.WaitAsync(stopping.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public void TheOrchestratorStartsAndIsWaitedForBeforeTheMigrationsAndItsRowWriterAfterThem()
        {
            var startup = File.ReadAllText(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.App/Startup.cs"));

            var started = Position("var (rowWriter, orchestratorRun) =");
            var waited = Position("WaitForWritableRespPrimary(cacheService,");
            var migrated = Position("RunFluentMigrator(dynamicEnvironment, cacheService, log);");
            var repositories = Position("cacheService.InstantiateRepositoriesTask =");
            var writing = Position("rowWriter.StartAsync");

            started.Should().BeLessThan(waited);
            waited.Should().BeLessThan(migrated);
            migrated.Should().BeLessThan(repositories);
            migrated.Should().BeLessThan(writing);

            return;

            int Position(string text)
            {
                var position = startup.IndexOf(text, StringComparison.Ordinal);
                position.Should().BeGreaterThan(0, text);

                return position;
            }
        }
    }
}