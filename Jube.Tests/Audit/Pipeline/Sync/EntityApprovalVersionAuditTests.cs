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
using FluentAssertions;
using Jube.Data.Query;
using Jube.Data.Query.Models;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Sync
{
    [Trait("Category", "Unit")]
    public sealed class EntityApprovalVersionAuditTests
    {
        private static EntityApprovalRow Row(int version, EntityApprovalState state, string user,
            int? required = null)
        {
            return new EntityApprovalRow(1, version, state, user, null, null, required);
        }

        [Fact]
        public void OneApprovalWithNoRecordedRequirementIsEnoughWhereTheDefaultIsOne()
        {
            ApprovalRequirements.Default.Should().Be(1);

            EntityApprovalResolver.EffectiveVersion([Row(2, EntityApprovalState.Approved, "Ann")], 2).Should().Be(2);
        }

        [Fact]
        public void TheSameApproverInADifferentCaseCountsOnceAgainstARequirementOfTwo()
        {
            List<EntityApprovalRow> rows =
            [
                Row(2, EntityApprovalState.Approved, "Ann", 2),
                Row(2, EntityApprovalState.Approved, "ann", 2)
            ];

            EntityApprovalResolver.EffectiveVersion(rows, 2).Should().BeNull();
        }

        [Fact]
        public void TwoDistinctApproversMeetARequirementOfTwo()
        {
            List<EntityApprovalRow> rows =
            [
                Row(2, EntityApprovalState.Approved, "Ann", 2),
                Row(2, EntityApprovalState.Approved, "Bob", 2)
            ];

            EntityApprovalResolver.EffectiveVersion(rows, 2).Should().Be(2);
        }

        [Fact]
        public void AVersionShortOfItsRequiredApprovalsFallsBackToTheLastFullyApprovedVersion()
        {
            List<EntityApprovalRow> rows =
            [
                Row(1, EntityApprovalState.Approved, "Ann"),
                Row(2, EntityApprovalState.Approved, "Ann", 2)
            ];

            EntityApprovalResolver.EffectiveVersion(rows, 2).Should().Be(1);
            EntityApprovalResolver.IsPending(rows, 2).Should().BeTrue();
        }

        [Fact]
        public void ARejectionOnAVersionVoidsItsApprovalsAndAnEarlierApprovedVersionStaysLive()
        {
            List<EntityApprovalRow> rows =
            [
                Row(1, EntityApprovalState.Approved, "Ann"),
                Row(2, EntityApprovalState.Approved, "Ann"),
                Row(2, EntityApprovalState.Rejected, "Bob")
            ];

            EntityApprovalResolver.EffectiveVersion(rows, 2).Should().Be(1);
            EntityApprovalResolver.IsRejected(rows, 2).Should().BeTrue();
            EntityApprovalResolver.IsPending(rows, 2).Should().BeFalse();
        }

        [Fact]
        public void AnApprovalOfAVersionNewerThanTheCurrentOneAndNoRowsAtAllYieldNoEffectiveVersion()
        {
            EntityApprovalResolver.EffectiveVersion([Row(3, EntityApprovalState.Approved, "Ann")], 2).Should()
                .BeNull();
            EntityApprovalResolver.EffectiveVersion([], 2).Should().BeNull();
        }

        [Fact]
        public void TheRequirementOfAVersionIsTheLargestRecordedOnItsApprovalsOrTheDefaultWhenNoneIsRecorded()
        {
            List<EntityApprovalRow> rows =
            [
                Row(2, EntityApprovalState.Approved, "Ann", 2),
                Row(2, EntityApprovalState.Approved, "Bob", 3),
                Row(2, EntityApprovalState.Rejected, "Cy", 9),
                Row(3, EntityApprovalState.Rejected, "Cy", 9)
            ];

            EntityApprovalResolver.RequiredApprovals(rows, 2).Should().Be(3);
            EntityApprovalResolver.RequiredApprovals(rows, 3).Should().Be(ApprovalRequirements.Default);
        }
    }
}
