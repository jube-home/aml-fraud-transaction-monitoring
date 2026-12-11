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

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class ThrottledLoggerAuditTests
    {
        [Fact]
        public void ALineIsWrittenOncePerIntervalAndTheNextCarriesTheSuppressedCount()
        {
            var key = $"ZzAuditKey{Guid.NewGuid():N}";
            var interval = TimeSpan.FromSeconds(60);
            var t0 = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var log = new TestLog();

            ThrottledLogger.Warn(log, key, interval, "m", t0).Should().BeTrue();
            ThrottledLogger.Warn(log, key, interval, "m", t0.AddSeconds(59.999)).Should().BeFalse();
            ThrottledLogger.Warn(log, key, interval, "m", t0.AddSeconds(60)).Should().BeTrue();
            ThrottledLogger.Warn(log, key, interval, "m", t0.AddSeconds(60)).Should().BeFalse();

            var lines = log.Entries.Where(e => e.Level == "WARN").Select(e => e.Message).ToList();
            lines.Should().HaveCount(2);
            lines[0].Should().Be("m");
            lines[1].Should().Contain("1 similar line(s) suppressed");
        }

        [Fact]
        public void ADisabledWarnLevelStillReportsTheDecisionButWritesNothing()
        {
            var key = $"ZzAuditKey{Guid.NewGuid():N}";
            var log = new TestLog(false);

            ThrottledLogger.Warn(log, key, TimeSpan.FromSeconds(60), "m",
                new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc)).Should().BeTrue();

            log.Entries.Should().BeEmpty();
        }
    }
}
