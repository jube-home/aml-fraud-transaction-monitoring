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
using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Service.Authentication;
using Svirfd.Index;
using Svirfd.Store;
using Xunit;

namespace Jube.Test.Svirfd.Library.AddressType
{
    [Trait("Category", "Unit")]
    public sealed class AddressTypeStoreTests
    {
        private static readonly DateTimeOffset start = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

        private static Task? RebuildOfAsync(IndexStore store)
        {
            var property = typeof(IndexStore).GetProperty("Rebuild", BindingFlags.Instance | BindingFlags.NonPublic);
            property.Should().NotBeNull();

            return (Task?)property!.GetValue(store);
        }

        private static SnapshotDelta SmallDelta(long from, long to)
        {
            Addr.TryParseCidr("20.250.0.0/24", out _, out var key, out _, out _).Should().BeTrue();
            var delta = new SnapshotDelta { FromSeq = from, ToSeq = to };
            delta.Ptr4.Add((key, 24, new PtrInfo("late.example.net", "Residential", "20.250.0.1")));
            return delta;
        }

        private static (IndexStore Store, FakeClock Clock, Snapshot First) Loaded()
        {
            var clock = new FakeClock(start);
            var store = new IndexStore(clock);
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 20, 64500, "A", 40, _ => "Hosting");
            var first = b.Build();
            store.Set(first);
            return (store, clock, first);
        }

        [Fact]
        public void AFullSnapshot_GetsAModelBeforeItIsServed()
        {
            var (store, _, first) = Loaded();
            store.Current.Should().BeSameAs(first);
            first.AddressType.Should().NotBeNull();
            first.AddressType!.BuiltAt.Should().Be(start.UtcDateTime);
            first.AddressType.Version.Should().Be("at-1");
            RebuildOfAsync(store).Should().BeNull();
        }

        [Fact]
        public void ADelta_CarriesTheModelOver_AndABuildIsNotRepeated()
        {
            var (store, clock, first) = Loaded();
            clock.Advance(TimeSpan.FromHours(23));
            var next = SmallDelta(10, 11).Apply(first);
            next.AddressType.Should().BeSameAs(first.AddressType, "the apply carries it");
            store.Set(next);
            RebuildOfAsync(store).Should().BeNull("23 hours is not yet a day");
            store.Current!.AddressType.Should().BeSameAs(first.AddressType);
        }

        [Fact]
        public async Task ADeltaAfterADay_IsServedAtOnceWithTheOldModel_AndTheModelIsRebuiltOffTheLookupPathAsync()
        {
            var (store, clock, first) = Loaded();
            var old = first.AddressType;
            clock.Advance(TimeSpan.FromHours(25));
            var next = SmallDelta(10, 11).Apply(first);
            store.Set(next);
            store.Current.Should().BeSameAs(next, "the swap does not wait for the rebuild");
            RebuildOfAsync(store).Should().NotBeNull();
            await RebuildOfAsync(store)!;

            next.AddressType.Should().NotBeSameAs(old);
            next.AddressType!.BuiltAt.Should().Be(clock.GetUtcNow().UtcDateTime);
            next.AddressType.Mix.Of(64500).Residential.Should()
                .Be(1, "the rebuilt model has read the delta's new block");
            var rebuild = RebuildOfAsync(store);
            clock.Advance(TimeSpan.FromHours(1));
            store.Set(SmallDelta(11, 12).Apply(next));
            RebuildOfAsync(store).Should().BeSameAs(rebuild, "an hour old model is left alone");
        }

        [Fact]
        public async Task ARebuildThatFinishesAfterANewerDelta_ReachesTheNewerSnapshotTooAsync()
        {
            var (store, clock, first) = Loaded();
            clock.Advance(TimeSpan.FromHours(25));
            var second = SmallDelta(10, 11).Apply(first);
            store.Set(second);
            var third = SmallDelta(11, 12).Apply(second);
            store.Set(third);
            await RebuildOfAsync(store)!;
            third.AddressType.Should().NotBeNull();
            third.AddressType!.BuiltAt.Should().Be(clock.GetUtcNow().UtcDateTime);
        }

        [Fact]
        public void ANewFullSnapshot_GetsAModelOfItsOwn_NotTheOldOnes()
        {
            var (store, clock, first) = Loaded();
            clock.Advance(TimeSpan.FromHours(2));
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 21, 64501, "B", 40, _ => "Residential");
            var again = b.Build();
            store.Set(again);
            again.AddressType.Should().NotBeSameAs(first.AddressType);
            again.AddressType!.BuiltAt.Should().Be(clock.GetUtcNow().UtcDateTime);
            again.AddressType.Mix.Of(64501).Residential.Should().Be(40);
            again.AddressType.Mix.Of(64500).Total.Should().Be(0);
        }
    }
}