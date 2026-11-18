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

using System;
using FluentAssertions;
using Jube.Process;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessTenantMapperTests
    {
        private readonly ProcessTenantMapper mapper = new();

        [Fact]
        public void ATenantMapsToAnEngineTenantIdAndBack()
        {
            mapper.ToEngineTenantId(42).Should().Be("jube-42");

            mapper.TryToTenantRegistryId("jube-42", out var id).Should().BeTrue();
            id.Should().Be(42);
        }

        [Theory]
        [InlineData("jube-")]
        [InlineData("jube-0")]
        [InlineData("jube--5")]
        [InlineData("jube-abc")]
        [InlineData("jube-1 ")]
        [InlineData("other-7")]
        [InlineData("")]
        public void ATenantIdThatIsNotOursIsNeverTreatedAsOne(string engineTenantId)
        {
            mapper.TryToTenantRegistryId(engineTenantId, out _).Should().BeFalse();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void AProcessCannotBeTiedToNoTenant(int tenantRegistryId)
        {
            var act = () => mapper.ToEngineTenantId(tenantRegistryId);

            act.Should().Throw<ArgumentOutOfRangeException>();
        }
    }
}
