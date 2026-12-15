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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Data.Helpers.Exceptions;
using Jube.Dto.PostgresLock;
using Jube.Service.PostgresLock;
using Xunit;

namespace Jube.Test.Service.PostgresLock
{
    using PostgresLockService = PostgresLockService;

    [Trait("Category", "Unit")]
    public sealed class PostgresLockServiceApplySortTests
    {
        private static PostgresLockDto NewRow(int pid, bool granted)
        {
            return new PostgresLockDto(pid, "postgres", null, "relation", "AccessShareLock", granted, null, null,
                false);
        }

        private static List<PostgresLockDto> Rows()
        {
            return [NewRow(300, true), NewRow(100, true), NewRow(200, false)];
        }

        [Fact]
        public void UnrecognisedSortFieldIsRefused()
        {
            var act = () => PostgresLockService.ApplySort(Rows(), "notARealColumn", null);

            act.Should().Throw<SortNotRecognisedException>().Which.Parameter.Should().Be("sortField");
        }

        [Theory]
        [InlineData("banana")]
        [InlineData("pid DESC NULLS FIRST")]
        [InlineData("asc; SELECT pg_sleep(0) -- ")]
        public void ASortDirectionThatIsNotAscOrDescIsRefusedWhetherOrNotASortFieldIsGiven(string sortDirection)
        {
            var withField = () => PostgresLockService.ApplySort(Rows(), "pid", sortDirection);
            var withoutField = () => PostgresLockService.ApplySort(Rows(), null, sortDirection);

            withField.Should().Throw<SortNotRecognisedException>().Which.Parameter.Should().Be("sortDirection");
            withoutField.Should().Throw<SortNotRecognisedException>().Which.Parameter.Should().Be("sortDirection");
        }

        [Fact]
        public void AnOmittedSortFieldListsTheWaitingLocksFirstAndThenByPid()
        {
            var result = PostgresLockService.ApplySort(Rows(), null, null);

            result.Select(r => r.Pid).Should().Equal(200, 100, 300);
        }

        [Fact]
        public void RecognisedSortFieldDefaultsToDescendingOrder()
        {
            var result = PostgresLockService.ApplySort(Rows(), "pid", null);

            result.Select(r => r.Pid).Should().Equal(300, 200, 100);
        }

        [Theory]
        [InlineData("asc")]
        [InlineData("ASC")]
        public void RecognisedSortFieldWithAscInAnyCaseSortsAscending(string sortDirection)
        {
            var result = PostgresLockService.ApplySort(Rows(), "pid", sortDirection);

            result.Select(r => r.Pid).Should().Equal(100, 200, 300);
        }
    }
}
