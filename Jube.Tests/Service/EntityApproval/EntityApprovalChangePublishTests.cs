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
using Jube.Data.Repository.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.Reactivity;
using Xunit;

namespace Jube.Test.Service.EntityApproval
{
    [Trait("Category", "Unit")]
    public sealed class EntityApprovalChangePublishTests
    {
        [Theory]
        [InlineData(EntityApprovalKind.EntityAnalysisModelList, "EntityAnalysisModelList")]
        [InlineData(EntityApprovalKind.EntityAnalysisModelListValue, "EntityAnalysisModelListValue")]
        [InlineData(EntityApprovalKind.ExhaustiveSearchInstance, "ExhaustiveSearchInstance")]
        public void ADecisionIsPublishedToItsOwnTenantAndAreaAsAnUpdateOfTheDecidedVersion(
            EntityApprovalKind kind, string area)
        {
            var bus = new CapturingBus();

            EntityApprovalChangePublish.FireAndForget(bus, kind, 7, 11, 3, "checker", TestLog.NoOp);

            bus.Published.Should().ContainSingle().Which.Should().BeEquivalentTo(
                new
                {
                    Area = area, TenantRegistryId = 7, Kind = ServiceChangeKind.Updated, EntityId = 11,
                    Version = 3, Actor = "checker"
                });
        }
    }
}