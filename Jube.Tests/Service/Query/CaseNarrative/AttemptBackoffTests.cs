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
using FluentAssertions;
using Jube.Service.Query.CaseNarrative;
using Xunit;

namespace Jube.Test.Service.Query.CaseNarrative
{
    [Trait("Category", "Unit")]
    public sealed class AttemptBackoffTests
    {
        [Fact]
        public void AFailureBacksTheCaseOffForADayOnTheSameFactsOnly()
        {
            var now = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc);
            // ReSharper disable once AccessToModifiedClosure
            var backoff = new AttemptBackoff(clock: () => now);

            backoff.RecordFailure(7, "a");

            backoff.IsBackedOff(7, "a").Should().BeTrue();
            backoff.IsBackedOff(7, "b").Should().BeFalse("changed facts are a different key");
            backoff.IsBackedOff(8, "a").Should().BeFalse();

            now = now.AddHours(23);
            backoff.IsBackedOff(7, "a").Should().BeTrue();

            now = now.AddHours(2);
            backoff.IsBackedOff(7, "a").Should().BeFalse("the entry expires after twenty four hours");
            backoff.Count.Should().Be(0, "an expired entry is removed when it is read");
        }

        [Fact]
        public void ASuccessRemovesTheEntry()
        {
            var backoff = new AttemptBackoff();

            backoff.RecordFailure(1, "a");
            backoff.Clear(1, "a");

            backoff.IsBackedOff(1, "a").Should().BeFalse();
            backoff.Count.Should().Be(0);
        }

        [Fact]
        public void TheDictionaryIsBoundedAndEvictsExpiredThenOldestEntries()
        {
            var now = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc);
            // ReSharper disable once AccessToModifiedClosure
            var backoff = new AttemptBackoff(capacity: 3, clock: () => now);

            for (var i = 0; i < 10; i++)
            {
                now = now.AddMinutes(1);
                backoff.RecordFailure(i, "h");
            }

            backoff.Count.Should().BeLessThanOrEqualTo(3);
            backoff.IsBackedOff(9, "h").Should().BeTrue("the newest entry is kept");
            backoff.IsBackedOff(0, "h").Should().BeFalse("the oldest entry was evicted");
        }
    }
}
