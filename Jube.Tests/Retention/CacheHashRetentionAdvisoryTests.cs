/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Engine.Retention;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Retention
{
    [Trait("Category", "Unit")]
    public sealed class CacheHashRetentionAdvisoryTests
    {
        private static Jube.DynamicEnvironment.DynamicEnvironment Environment(string offload, string purge, string dryRun)
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["RespHsetOffloadToPostgres"] = offload,
                ["EnableRetentionPurge"] = purge,
                ["RetentionPurgeDryRun"] = dryRun
            });
        }

        [Theory]
        [InlineData("True", "False", "True", true)]
        [InlineData("True", "False", "False", true)]
        [InlineData("True", "True", "True", true)]
        [InlineData("True", "True", "False", false)]
        [InlineData("False", "False", "True", false)]
        [InlineData("False", "True", "False", false)]
        public void TheAdvisoryAppliesOnlyWhenTheOffloadIsOnAndThePurgeIsNotDeletingForReal(
            string offload, string purge, string dryRun, bool expected)
        {
            CacheHashRetentionAdvisory.Applies(Environment(offload, purge, dryRun)).Should().Be(expected);
        }

        [Fact]
        public void ItWarnsOnceAtStartUpWhenItAppliesAndSaysNothingWhenItDoesNot()
        {
            var warned = new TestLog();
            var quiet = new TestLog();

            CacheHashRetentionAdvisory.WarnWhenApplicable(Environment("True", "False", "True"), warned);
            CacheHashRetentionAdvisory.WarnWhenApplicable(Environment("True", "True", "False"), quiet);

            warned.Entries.Should().ContainSingle(e => e.Level == "WARN"
                                                       && e.Message == CacheHashRetentionAdvisory.Message);
            quiet.Entries.Should().BeEmpty();
        }
    }
}
