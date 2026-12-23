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
using Jube.BackgroundJobs;
using Xunit;

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class BackgroundJobRunAuditTests
    {
        [Fact]
        public void ARunIsCountedOnceHoweverOftenItIsDisposedAndItsItemsAndFailureAreSummed()
        {
            var job = new BackgroundJobRegistry().Register("ZzAuditRunJob");

            using var first = job.Start();
            first.Items(2);
            first.Items(3);
            first.Failed(new InvalidOperationException("boom"));
            first.Dispose();
            first.Dispose();

            using var second = job.Start();
            second.Skipped();
            second.Dispose();

            var sample = job.Sample();
            sample.Runs.Should().Be(2);
            sample.Items.Should().Be(5);
            sample.Failures.Should().Be(1);
            sample.Skipped.Should().Be(1);
            sample.ConsecutiveFailures.Should().Be(0);
            sample.LastError.Should().NotBeNullOrEmpty();
            sample.LastError.Should().NotContain("boom");
        }
    }
}