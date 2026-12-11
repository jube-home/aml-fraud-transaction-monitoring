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


using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class ApprovalRequirementSqlAuditTests
    {
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void TheRequirementIsRecordedOnlyOnApprovedRowsThatHaveNoneAndNothingIsDeleted(int required)
        {
            var sql = ModelData.BuildRequirementSql(required);

            sql.Should().Contain($"set \"RequiredApprovals\" = {required}");
            sql.Should().Contain("where \"RequiredApprovals\" is null and \"StateId\" = 1");
            Regex.Matches(sql, "update ", RegexOptions.IgnoreCase).Should().HaveCount(1);
            sql.Should().NotContainEquivalentOf("delete");
        }
    }
}
