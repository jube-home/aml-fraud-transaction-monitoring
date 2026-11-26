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
using FluentAssertions;
using Jube.BackgroundJobs;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Engine.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class ThrottledLoggerTests
    {
        private static readonly TimeSpan interval = TimeSpan.FromSeconds(60);

        [Fact]
        public void TheFirstLineIsWrittenAndRepeatsInsideTheIntervalAreSuppressed()
        {
            var log = new TestLog();
            var key = Guid.NewGuid().ToString();
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            ThrottledLogger.Warn(log, key, interval, "full", start).Should().BeTrue();
            ThrottledLogger.Warn(log, key, interval, "full", start.AddSeconds(1)).Should().BeFalse();
            ThrottledLogger.Warn(log, key, interval, "full", start.AddSeconds(59)).Should().BeFalse();

            log.Entries.Should().ContainSingle(e => e.Level == "WARN");
        }

        [Fact]
        public void TheNextLineAfterTheIntervalCountsWhatWasSuppressed()
        {
            var log = new TestLog();
            var key = Guid.NewGuid().ToString();
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            ThrottledLogger.Warn(log, key, interval, "full", start);
            ThrottledLogger.Warn(log, key, interval, "full", start.AddSeconds(1));
            ThrottledLogger.Warn(log, key, interval, "full", start.AddSeconds(2));
            ThrottledLogger.Warn(log, key, interval, "full", start.AddSeconds(61)).Should().BeTrue();

            var second = log.Entries.Where(e => e.Level == "WARN").Skip(1).Single();

            second.Message.Should().Contain("2 similar line(s) suppressed");
        }

        [Fact]
        public void DifferentKeysAreThrottledIndependently()
        {
            var log = new TestLog();
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            ThrottledLogger.Warn(log, Guid.NewGuid().ToString(), interval, "a", start).Should().BeTrue();
            ThrottledLogger.Warn(log, Guid.NewGuid().ToString(), interval, "b", start).Should().BeTrue();

            log.Entries.Count(e => e.Level == "WARN").Should().Be(2);
        }
    }
}
