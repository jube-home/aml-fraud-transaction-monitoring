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
using Jube.Data.Query;
using Jube.Data.Repository.Models;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.EntityApproval
{
    [Trait("Category", "Unit")]
    public sealed class ApprovalsRequiredMasterParityTests
    {
        private static int Branch(string? value)
        {
            return ApprovalRequirements.FromSettings(name => name == "ApprovalsRequired" ? value! : null!)
                .For(EntityApprovalKind.EntityAnalysisModel);
        }

        [Theory]
        [InlineData(null, 1)]
        [InlineData("", 1)]
        [InlineData("abc", 1)]
        [InlineData("-1", 1)]
        [InlineData("1", 1)]
        [InlineData("2", 2)]
        [InlineData("10", 10)]
        public void TheSettingResolvesAsItDidOnMasterForInputsWhereTheyAgree(string? value, int expected)
        {
            MasterApprovalsRequiredResolver.Resolve(value).Should().Be(expected);
            Branch(value).Should().Be(expected);
        }

        [Fact]
        public void ZeroNowSwitchesApprovalOffWhereMasterRequiredOne()
        {
            MasterApprovalsRequiredResolver.Resolve("0").Should().Be(1);
            Branch("0").Should().Be(0);
        }

        [Theory]
        [InlineData("11", 11)]
        [InlineData("50", 50)]
        [InlineData(" 2", 2)]
        [InlineData("+2", 2)]
        public void ValuesMasterAcceptedAboveTenOrWithWhitespaceOrASignResolveAsTheyDidOnMaster(string value,
            int masterValue)
        {
            MasterApprovalsRequiredResolver.Resolve(value).Should().Be(masterValue);
            Branch(value).Should().Be(masterValue);
        }

        [Theory]
        [InlineData(" 0")]
        [InlineData("+0")]
        public void AZeroWrittenAnyOtherWayThanExactlyZeroStillNeedsOneApprovalAsOnMaster(string value)
        {
            MasterApprovalsRequiredResolver.Resolve(value).Should().Be(1);
            Branch(value).Should().Be(1);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("-1")]
        [InlineData("0")]
        [InlineData(" 0")]
        [InlineData("+0")]
        [InlineData("1")]
        [InlineData("2")]
        [InlineData(" 2")]
        [InlineData("+2")]
        [InlineData("11")]
        public void TheRequirementTheUpgradeRecordsOnExistingApprovalsIsTheOneMasterResolved(string? value)
        {
            ModelData.ResolveVersionOneRequirement(value).Should().Be(MasterApprovalsRequiredResolver.Resolve(value));
        }
    }
}
