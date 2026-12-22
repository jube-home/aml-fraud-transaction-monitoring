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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Monitoring;
using Npgsql;
using Xunit;

namespace Jube.Test.Monitoring
{
    [Trait("Category", "Unit")]
    public sealed class PlatformHoldProbeTests
    {
        private static PlatformHoldProbe Probe(Func<CancellationToken, Task<bool>> read, List<string> log)
        {
            return new PlatformHoldProbe(read, log.Add);
        }

        [Fact]
        public async Task AHeldRowIsReadAsHeldAndTheTransitionIsLoggedOnceAsync()
        {
            var log = new List<string>();
            var probe = Probe(_ => Task.FromResult(true), log);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();
            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();
            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();

            probe.Held.Should().BeTrue();
            log.Should().ContainSingle().Which.Should().Contain("held");
        }

        [Fact]
        public async Task AReleasedRowIsReadAsNotHeldAndNothingIsLoggedAsync()
        {
            var log = new List<string>();
            var probe = Probe(_ => Task.FromResult(false), log);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();
            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();

            log.Should().BeEmpty();
        }

        [Fact]
        public async Task AReleaseAfterAHoldIsLoggedAsATransitionAsync()
        {
            var log = new List<string>();
            var held = true;
            // ReSharper disable once AccessToModifiedClosure
            var probe = Probe(_ => Task.FromResult(held), log);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();

            held = false;

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();

            log.Should().HaveCount(2);
            log[1].Should().Contain("released");
        }

        [Fact]
        public async Task AFailedReadKeepsThePreviousAnswerWhenHeldAsync()
        {
            var log = new List<string>();
            var fail = false;
            // ReSharper disable once AccessToModifiedClosure
            var probe = Probe(_ => fail ? throw new InvalidOperationException("away") : Task.FromResult(true), log);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();

            fail = true;

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();
            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();

            log.Should().HaveCount(2, "one transition to held and one note for the failure streak");
        }

        [Fact]
        public async Task AFailedReadKeepsThePreviousAnswerWhenNotHeldAsync()
        {
            var log = new List<string>();
            var probe = Probe(_ => throw new InvalidOperationException("away"), log);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();

            probe.Held.Should().BeFalse();
        }

        [Fact]
        public async Task ASuccessfulReadEndsAFailureStreakSoTheNextFailureIsNotedAgainAsync()
        {
            var log = new List<string>();
            var fail = true;
            // ReSharper disable once AccessToModifiedClosure
            var probe = Probe(_ => fail ? throw new InvalidOperationException("away") : Task.FromResult(false), log);

            await probe.IsHeldAsync(CancellationToken.None);
            fail = false;
            await probe.IsHeldAsync(CancellationToken.None);
            fail = true;
            await probe.IsHeldAsync(CancellationToken.None);

            log.Should().HaveCount(2);
        }

        [Fact]
        public async Task AMissingTableMeansNotHeldAndReleasesAPreviousHoldAsync()
        {
            var log = new List<string>();
            var missing = false;
            // ReSharper disable once AccessToModifiedClosure
            var probe = Probe(_ => missing
                ? throw new PostgresException("relation does not exist", "ERROR", "ERROR",
                    PostgresErrorCodes.UndefinedTable)
                : Task.FromResult(true), log);

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeTrue();

            missing = true;

            (await probe.IsHeldAsync(CancellationToken.None)).Should().BeFalse();
        }

        [Fact]
        public async Task ACancelledTokenPropagatesInsteadOfBeingTreatedAsAFailedReadAsync()
        {
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            var probe = Probe(Task.FromCanceled<bool>, []);

            // ReSharper disable once AccessToDisposedClosure
            var act = async () => await probe.IsHeldAsync(source.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }
    }
}