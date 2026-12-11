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
using Jube.Data.Query.GetModelGovernanceOverdueCountsQuery;
using Jube.Service.Query.ModelGovernance;
using Xunit;

namespace Jube.Test.Service.Query.ModelGovernance
{
    [Trait("Category", "Unit")]
    public sealed class ModelGovernanceReviewRecipientsTests
    {
        private static GetModelGovernanceOverdueCountsQueryDto Overdue(string owner, int count) =>
            new() { TenantRegistryId = 1, OwnerUser = owner, Overdue = count };

        [Fact]
        public void AnOwnerWhoIsAHolderAloneIsToldOfTheirOwnModels()
        {
            ModelGovernanceReviewRecipients.Resolve([Overdue("ann", 2)], ["Ann", "Bob"])
                .Should().ContainSingle().Which.Should().BeEquivalentTo(new { Key = "Ann", Value = 2 });
        }

        [Fact]
        public void AModelWhoseOwnerIsNotAHolderGoesToEveryHolderOnTopOfTheirOwn()
        {
            var counts = ModelGovernanceReviewRecipients.Resolve(
                [Overdue("Ann", 1), Overdue("Gone", 1), Overdue("Head of Fraud", 3)], ["Ann", "Bob"]);

            counts.Should().HaveCount(2);
            (counts["ann"], counts["Bob"]).Should().Be((5, 4));
        }

        [Fact]
        public void NoHoldersGivesNobodyToTell()
        {
            ModelGovernanceReviewRecipients.Resolve([Overdue("Ann", 1)], []).Should().BeEmpty();
        }
    }
}
