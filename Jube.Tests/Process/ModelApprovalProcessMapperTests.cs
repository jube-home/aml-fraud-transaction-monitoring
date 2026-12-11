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
using Jube.Dto.Repository.ModelApprovalProcess;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Repository.ProcessBinding;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ModelApprovalProcessMapperTests
    {
        [Fact]
        public void AnApprovalProcessIsAlwaysAModelBindingThatDecidesTheApprovalOfAChange()
        {
            var binding = ModelApprovalProcessMapper.ToBinding(new ModelApprovalProcessDto
            {
                EntityGuid = Guid.NewGuid(),
                DefinitionKey = "approval-review",
                RequiredApprovers = 2,
                AllowOutside = false
            });

            binding.EntityKind.Should().Be(6);
            binding.DecisionKindId.Should().Be(9);
            binding.Mode.Should().Be(2);
            binding.RequiredApprovers.Should().Be(2);
            binding.AllowOutside.Should().BeFalse();
        }

        [Theory]
        [InlineData(4, 1)]
        [InlineData(3, 9)]
        [InlineData(6, 0)]
        public void ABindingThatIsNotAModelApprovalIsNotFound(int entityKind, int decision)
        {
            var act = () => ModelApprovalProcessMapper.ToModelApproval(new ProcessBindingDto
            {
                EntityKind = entityKind,
                DecisionKindId = decision
            });

            act.Should().Throw<NotFoundException>();
        }
    }
}
