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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Service")]
    [Collection(MasterUpgradeCollection.Name)]
    public sealed class UpgradeModelColumnsAuditTests(MasterUpgradeFixture fixture)
    {
        [Theory]
        [InlineData("ActiveModelGuid", "ZzTestActiveModel", 1, "$.a", "$.d")]
        [InlineData("InactiveModelGuid", "ZzTestInactiveModel", 0, "$.b", "$.e")]
        public async Task AModelKeepsItsActiveStateNameAndXPathsThroughTheUpgradeAsync(string which, string name,
            int active,
            string entry, string reference)
        {
            var guid = which == "ActiveModelGuid" ? fixture.ActiveModelGuid : fixture.InactiveModelGuid;
            var db = fixture.Database;

            (await db.ScalarAsync<string>($"select \"Name\" from \"EntityAnalysisModel\" where \"Guid\" = '{guid}'"))
                .Should().Be(name);
            (await db.ScalarAsync<int>($"select \"Active\" from \"EntityAnalysisModel\" where \"Guid\" = '{guid}'"))
                .Should().Be(active);
            (await db.ScalarAsync<string>(
                $"select \"EntryXPath\" from \"EntityAnalysisModel\" where \"Guid\" = '{guid}'")).Should().Be(entry);
            (await db.ScalarAsync<string>(
                    $"select \"ReferenceDateXPath\" from \"EntityAnalysisModel\" where \"Guid\" = '{guid}'")).Should()
                .Be(reference);
        }
    }
}