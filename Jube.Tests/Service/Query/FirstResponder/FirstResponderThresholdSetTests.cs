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

using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Models;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderThresholdSetTests
    {
        private static readonly FirstResponderCheck[] editable =
            [.. FirstResponderCatalogue.All.Where(w => !FirstResponderSourceChecks.IsFailedKey(w.Key)).Take(2)];

        private static readonly FirstResponderCheck failed =
            FirstResponderCatalogue.All.First(f => FirstResponderSourceChecks.IsFailedKey(f.Key));

        [Fact]
        public void AnEmptySetResolvesEveryCheckToItsDefaultAndHasNoHash()
        {
            FirstResponderThresholdSet.Empty.Hash.Should().BeNull();

            foreach (var check in FirstResponderCatalogue.All)
            {
                FirstResponderThresholdSet.Empty.For(check).Should()
                    .Be(new FirstResponderResolvedThreshold(check.DefaultThreshold,
                        FirstResponderThresholdSource.Default, true));
            }
        }

        [Fact]
        public void AnOverrideReplacesTheDefaultAndIsMarkedAsAnOverride()
        {
            var set = new FirstResponderThresholdSet([
                new FirstResponderThresholdOverride(editable[0].Key, 42.5, true)
            ]);

            set.For(editable[0]).Should()
                .Be(new FirstResponderResolvedThreshold(42.5, FirstResponderThresholdSource.Override, true));
            set.For(editable[1]).Source.Should().Be(FirstResponderThresholdSource.Default);
            set.Hash.Should().NotBeNull();
        }

        [Fact]
        public void AMutedOverrideWithNoValueIsInactiveAndKeepsTheDefaultAsItsSource()
        {
            var set = new FirstResponderThresholdSet(
                [new FirstResponderThresholdOverride(editable[0].Key, null, false)]);

            set.For(editable[0]).Should().Be(new FirstResponderResolvedThreshold(editable[0].DefaultThreshold,
                FirstResponderThresholdSource.Default, false));
        }

        [Fact]
        public void AFailedCheckCanBeMutedButItsFixedValueIsNeverReplaced()
        {
            var set = new FirstResponderThresholdSet([new FirstResponderThresholdOverride(failed.Key, 99, false)]);

            set.For(failed).Should()
                .Be(new FirstResponderResolvedThreshold(failed.DefaultThreshold, FirstResponderThresholdSource.Default,
                    false));
        }

        [Fact]
        public void AKeyTheCatalogueNoLongerKnowsIsIgnoredAndLeavesTheHashAlone()
        {
            var set = new FirstResponderThresholdSet([new FirstResponderThresholdOverride("Retired.Check", 1, true)]);

            set.Count.Should().Be(0);
            set.Hash.Should().BeNull();
        }

        [Fact]
        public void TheHashDependsOnTheOverridesNotOnTheirOrder()
        {
            var first = new FirstResponderThresholdOverride(editable[0].Key, 1, true);
            var second = new FirstResponderThresholdOverride(editable[1].Key, null, false);

            var forwards = new FirstResponderThresholdSet([first, second]).Hash;
            var backwards = new FirstResponderThresholdSet([second, first]).Hash;
            var changed = new FirstResponderThresholdSet([first with { OverrideValue = 2 }, second]).Hash;

            forwards.Should().Be(backwards).And.HaveLength(64);
            changed.Should().NotBe(forwards);
        }
    }
}