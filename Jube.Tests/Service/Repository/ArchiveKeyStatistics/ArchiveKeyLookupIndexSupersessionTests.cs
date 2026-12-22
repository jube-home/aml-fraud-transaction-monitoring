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

using FluentAssertions;
using Jube.Data.Query.GetArchiveKeyIndexStatisticsQuery;
using Jube.Service.Repository.ArchiveKeyStatistics;
using Xunit;

namespace Jube.Test.Service.Repository.ArchiveKeyStatistics
{
    [Trait("Category", "Unit")]
    public sealed class ArchiveKeyLookupIndexSupersessionTests
    {
        private const string Name = "IX_ArchiveKey_Key_KeyValueString";
        private const string LiveRows = "(\"Deleted\" = 0)";

        [Fact]
        public void AnUnfilteredLookupBesideAValidFilteredOneNeedsNoRebuild()
        {
            var earlier = Index(Name, null);

            ArchiveKeyStatisticsService.AwaitsRebuild(earlier, [earlier, Index(Name + "_Partial", LiveRows)])
                .Should().BeFalse();
        }

        [Fact]
        public void AnUnfilteredLookupOnItsOwnAwaitsRebuild()
        {
            var earlier = Index(Name, null);

            ArchiveKeyStatisticsService.AwaitsRebuild(earlier, [earlier]).Should().BeTrue();
        }

        [Fact]
        public void AnUnfilteredLookupBesideAnInvalidFilteredOneAwaitsRebuild()
        {
            var earlier = Index(Name, null);

            ArchiveKeyStatisticsService.AwaitsRebuild(earlier,
                [earlier, Index(Name + "_Partial", LiveRows, false)]).Should().BeTrue();
        }

        [Fact]
        public void AnUnfilteredReplacementAwaitsRebuild()
        {
            var replacement = Index(Name + "_Partial", null);

            ArchiveKeyStatisticsService.AwaitsRebuild(replacement, [replacement]).Should().BeTrue();
        }

        private static GetArchiveKeyIndexStatisticsQueryDto Index(string name, string? predicate, bool valid = true)
        {
            return new GetArchiveKeyIndexStatisticsQueryDto
                { IndexName = name, Predicate = predicate!, IsValid = valid };
        }
    }
}