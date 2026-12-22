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

using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Repository.CaseSuppression;
using Jube.Service.Repository.CaseSuppression.Models;
using Xunit;

namespace Jube.Test.Service.Repository.CaseSuppression
{
    [Trait("Category", "Unit")]
    public sealed class CaseSuppressionMakerStandingTests
    {
        private const int RequestTenant = 7;

        private static CaseSuppressionMakerFacts Facts(bool isUser = true, bool isActive = true,
            int? tenant = RequestTenant,
            bool holdsOverride = true, bool holdsForce = true) =>
            new(isUser, isActive, tenant, holdsOverride, holdsForce);

        [Fact]
        public void AMakerWhoCanApplyTheRequestHasNoBlock()
        {
            var result = CaseSuppressionMakerStanding.Resolve(Facts(), true, RequestTenant);

            result.Block.Should().Be(CaseSuppressionApplyBlock.None);
            result.PermissionId.Should().BeNull();
        }

        [Fact]
        public void NoLiveUserOfThatNameIsNotAUser()
        {
            var result = CaseSuppressionMakerStanding.Resolve(Facts(isUser: false), false, RequestTenant);

            result.Block.Should().Be(CaseSuppressionApplyBlock.MakerNotAUser);
            result.PermissionId.Should().BeNull();
        }

        [Fact]
        public void AUserWithNoTenantRowIsNotAUser()
        {
            CaseSuppressionMakerStanding.Resolve(Facts(tenant: null), false, RequestTenant).Block.Should()
                .Be(CaseSuppressionApplyBlock.MakerNotAUser);
        }

        [Fact]
        public void ALockedOrSwitchedOffMakerIsNotActive()
        {
            CaseSuppressionMakerStanding.Resolve(Facts(isActive: false), false, RequestTenant).Block.Should()
                .Be(CaseSuppressionApplyBlock.MakerNotActive);
        }

        [Fact]
        public void AMakerWorkingInAnotherTenantIsRefusedWhoeverTheyAre()
        {
            var result = CaseSuppressionMakerStanding.Resolve(Facts(tenant: RequestTenant + 1), true, RequestTenant);

            result.Block.Should().Be(CaseSuppressionApplyBlock.MakerInAnotherTenant);
            result.PermissionId.Should().BeNull();
        }

        [Fact]
        public void AMakerWithoutPermissionTwoLacksItAndNamesIt()
        {
            var result = CaseSuppressionMakerStanding.Resolve(Facts(holdsOverride: false), false, RequestTenant);

            result.Block.Should().Be(CaseSuppressionApplyBlock.MakerLacksPermission);
            result.PermissionId.Should().Be(CaseSuppressionService.OverridePermission);
        }

        [Fact]
        public void AForceTargetNeedsPermissionSixtyTwoAndNamesIt()
        {
            var result = CaseSuppressionMakerStanding.Resolve(Facts(holdsForce: false), true, RequestTenant);

            result.Block.Should().Be(CaseSuppressionApplyBlock.MakerLacksPermission);
            result.PermissionId.Should().Be(CaseSuppressionService.ForcePermission);
        }

        [Fact]
        public void ASuppressTargetDoesNotNeedPermissionSixtyTwo()
        {
            CaseSuppressionMakerStanding.Resolve(Facts(holdsForce: false), false, RequestTenant).Block.Should()
                .Be(CaseSuppressionApplyBlock.None);
        }

        [Fact]
        public void TheFirstFactThatAppliesWins()
        {
            var everythingWrong = Facts(false, false, RequestTenant + 1, false, false);

            CaseSuppressionMakerStanding.Resolve(everythingWrong, true, RequestTenant).Block.Should()
                .Be(CaseSuppressionApplyBlock.MakerNotAUser);
            CaseSuppressionMakerStanding.Resolve(everythingWrong with { IsUser = true }, true, RequestTenant).Block
                .Should().Be(CaseSuppressionApplyBlock.MakerNotActive);
            CaseSuppressionMakerStanding.Resolve(everythingWrong with { IsUser = true, IsActive = true }, true,
                RequestTenant).Block.Should().Be(CaseSuppressionApplyBlock.MakerInAnotherTenant);
            CaseSuppressionMakerStanding.Resolve(
                everythingWrong with { IsUser = true, IsActive = true, WorkingTenantRegistryId = RequestTenant }, true,
                RequestTenant).PermissionId.Should().Be(CaseSuppressionService.OverridePermission);
            CaseSuppressionMakerStanding.Resolve(
                    Facts(holdsOverride: true, holdsForce: false), true, RequestTenant).PermissionId.Should()
                .Be(CaseSuppressionService.ForcePermission);
        }

        [Fact]
        public void TheStandingTakesNoLandlordInputAndJudgesOnlyThePermissionsHeld()
        {
            typeof(CaseSuppressionMakerFacts).GetProperties().Select(p => p.Name).Should()
                .NotContain(n => n.Contains("Landlord"));
            CaseSuppressionMakerStanding.Resolve(Facts(holdsOverride: true, holdsForce: true), true, RequestTenant)
                .Block.Should().Be(CaseSuppressionApplyBlock.None);
        }
    }
}