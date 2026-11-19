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
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.AskJooby.Settings.Models;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobySettingsCacheTests
    {
        private sealed class CountingStore : IAskJoobySettingOverrideStore
        {
            public int Reads;
            public string Value = "200";

            public Task<IReadOnlyList<AskJoobySettingOverride>> ListAsync(int tenantRegistryId,
                CancellationToken token = default)
            {
                Reads++;

                return Task.FromResult<IReadOnlyList<AskJoobySettingOverride>>(
                    [new AskJoobySettingOverride(null, "AskJoobyRootWallClockSeconds", Value, 1)]);
            }
        }

        private sealed class NoEnvironment : IAskJoobySettingEnvironment
        {
            public string? Explicit(string key)
            {
                return null;
            }
        }

        [Fact]
        public async Task ASecondCallWithinThirtySecondsReusesTheResolvedValuesAsync()
        {
            var store = new CountingStore();
            var time = new SettableTimeProvider();
            var settings = new AskJoobySettings(store, new NoEnvironment(), time);

            var first = await settings.SnapshotAsync(3);

            time.Advance(TimeSpan.FromSeconds(29));

            var second = await settings.SnapshotAsync(3);

            store.Reads.Should().Be(1);
            second.Should().BeSameAs(first);
        }

        [Fact]
        public async Task AChangeIsSeenOnceTheThirtySecondsHavePassedAsync()
        {
            var store = new CountingStore();
            var time = new SettableTimeProvider();
            var settings = new AskJoobySettings(store, new NoEnvironment(), time);

            var before = await settings.SnapshotAsync(3);

            store.Value = "100";
            time.Advance(TimeSpan.FromSeconds(31));

            var after = await settings.SnapshotAsync(3);

            before.Int32("AskJoobyRootWallClockSeconds").Should().Be(200);
            after.Int32("AskJoobyRootWallClockSeconds").Should().Be(100);
            after.Stamp.Should().NotBe(before.Stamp);
        }

        [Fact]
        public async Task InvalidatingMakesTheNextCallReadAgainOnTheWritingNodeAsync()
        {
            var store = new CountingStore();
            var settings = new AskJoobySettings(store, new NoEnvironment(), new SettableTimeProvider());

            await settings.SnapshotAsync(3);

            store.Value = "100";
            settings.Invalidate();

            (await settings.SnapshotAsync(3)).Int32("AskJoobyRootWallClockSeconds").Should().Be(100);
        }

        [Fact]
        public async Task ASnapshotAlreadyTakenIsNotChangedByALaterWriteAsync()
        {
            var store = new CountingStore();
            var settings = new AskJoobySettings(store, new NoEnvironment(), new SettableTimeProvider());

            var held = await settings.SnapshotAsync(3);

            store.Value = "100";
            settings.Invalidate();
            await settings.SnapshotAsync(3);

            held.Int32("AskJoobyRootWallClockSeconds").Should().Be(200);
        }

        [Fact]
        public async Task EachTenantIsCachedSeparatelyAsync()
        {
            var store = new CountingStore();
            var settings = new AskJoobySettings(store, new NoEnvironment(), new SettableTimeProvider());

            await settings.SnapshotAsync(3);
            await settings.SnapshotAsync(4);

            store.Reads.Should().Be(2);
        }
    }
}
