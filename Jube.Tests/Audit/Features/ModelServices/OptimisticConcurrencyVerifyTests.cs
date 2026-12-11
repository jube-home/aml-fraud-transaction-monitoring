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
using Jube.Data.Helpers;
using Jube.Data.Helpers.Exceptions;
using Xunit;

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Unit")]
    public sealed class OptimisticConcurrencyVerifyTests
    {
        [Theory]
        [InlineData(null, 3)]
        [InlineData(0, 3)]
        [InlineData(-1, 3)]
        [InlineData(int.MinValue, 3)]
        [InlineData(3, 3)]
        [InlineData(null, null)]
        public void AVersionThatIsAbsentNotPositiveOrCurrentIsNotRefused(int? supplied, int? current)
        {
            var act = () => OptimisticConcurrency.Verify(supplied, current);

            act.Should().NotThrow();
        }

        [Theory]
        [InlineData(2, 3)]
        [InlineData(4, 3)]
        [InlineData(5, null)]
        public void APositiveVersionThatIsNotTheCurrentOneIsRefusedWithBothVersionsCarried(int supplied, int? current)
        {
            var act = () => OptimisticConcurrency.Verify(supplied, current);

            var thrown = act.Should().Throw<VersionConflictException>().Which;
            thrown.SuppliedVersion.Should().Be(supplied);
            thrown.CurrentVersion.Should().Be(current);
        }
    }
}
