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
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.EntityApproval
{
    [Trait("Category", "Unit")]
    public sealed class EntityApprovalResolverMasterParityTests
    {
        private static EntityApprovalRow Approved(int version, string by, int? required = null)
        {
            return new EntityApprovalRow(1, version, EntityApprovalState.Approved, by, null, null, required);
        }

        private static EntityApprovalRow Rejected(int version, string by)
        {
            return new EntityApprovalRow(1, version, EntityApprovalState.Rejected, by, "no", null);
        }

        public static IEnumerable<object?[]> MasterWrittenRows()
        {
            yield return [new List<EntityApprovalRow>(), 1, null];
            yield return [new List<EntityApprovalRow> { Approved(1, "a") }, 1, 1];
            yield return [new List<EntityApprovalRow> { Approved(1, "a") }, 2, 1];
            yield return [new List<EntityApprovalRow> { Approved(1, "a"), Rejected(2, "b") }, 2, 1];
            yield return [new List<EntityApprovalRow> { Approved(1, "a"), Approved(2, "a"), Rejected(3, "b") }, 3, 2];
            yield return [new List<EntityApprovalRow> { Rejected(2, "b") }, 2, null];
        }

        [Theory]
        [MemberData(nameof(MasterWrittenRows))]
        public void RowsWrittenByMasterResolveAsTheMasterResolverDidWithOneApprovalRequired(
            List<EntityApprovalRow> rows, int current, int? expected)
        {
            EntityApprovalResolver.EffectiveVersion(rows, current).Should().Be(expected);
            MasterEntityApprovalResolver.EffectiveVersion(rows, current).Should().Be(expected);
        }

        [Fact]
        public void RowsCarryingARequirementOfTwoResolveAsTheMasterResolverDidWithTwoRequired()
        {
            var cases = new (List<EntityApprovalRow> Rows, int? Expected)[]
            {
                ([Approved(1, "a", 2), Approved(1, "b", 2)], 1),
                ([Approved(1, "a", 2), Approved(1, "b", 2), Approved(2, "a", 2)], 1),
                ([Approved(1, "a", 2), Approved(1, "b", 2), Approved(2, "a", 2), Approved(2, "A", 2)], 1),
                ([Approved(1, "a", 2), Approved(1, "b", 2), Approved(2, "a", 2), Approved(2, "b", 2)], 2)
            };

            foreach (var (rows, expected) in cases)
            {
                EntityApprovalResolver.EffectiveVersion(rows, 2).Should().Be(expected);
                MasterEntityApprovalResolver.EffectiveVersion(rows, 2, 2).Should().Be(expected);
            }
        }
    }
}
