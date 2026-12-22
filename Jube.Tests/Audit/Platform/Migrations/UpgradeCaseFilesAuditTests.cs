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
    public sealed class UpgradeCaseFilesAuditTests(MasterUpgradeFixture fixture)
    {
        [Fact]
        public async Task EveryCaseFileHasAParentNoteOfTheSameCaseAndKeepsItsBytesAsync()
        {
            var db = fixture.Database;

            (await db.ScalarAsync<int>($"""
                                        select count(*) from "CaseFile" f join "CaseNote" n on n."Id" = f."CaseNoteId" and n."CaseId" = f."CaseId"
                                        where f."CaseId" = {fixture.CaseId}
                                        """)).Should().Be(1);

            (await db.ScalarAsync<string>(
                    $"select encode(\"Object\", 'hex') from \"CaseFile\" where \"CaseId\" = {fixture.CaseId}"))
                .Should().Be(MasterUpgradeFixture.CaseFileHex);

            (await db.ScalarAsync<string>(
                    $"select \"Note\" from \"CaseNote\" where \"CaseId\" = {fixture.CaseId} and \"Note\" = '{MasterUpgradeFixture.CaseNoteText}'"))
                .Should().Be(MasterUpgradeFixture.CaseNoteText);
        }

        [Fact]
        public async Task RunningTheMigrationsAgainAddsNoSecondParentNoteForTheFileAsync()
        {
            var db = fixture.Database;
            var before =
                await db.ScalarAsync<int>($"select count(*) from \"CaseNote\" where \"CaseId\" = {fixture.CaseId}");

            await db.MigrateAsync();

            (await db.ScalarAsync<int>($"select count(*) from \"CaseNote\" where \"CaseId\" = {fixture.CaseId}"))
                .Should().Be(before);
        }
    }
}