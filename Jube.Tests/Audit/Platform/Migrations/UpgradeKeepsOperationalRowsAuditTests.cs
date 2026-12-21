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
    public sealed class UpgradeKeepsOperationalRowsAuditTests(MasterUpgradeFixture fixture)
    {
        [Fact]
        public async Task TheArchiveRowKeepsItsIdPayloadElevationCountAndEntryGuidAsync()
        {
            var db = fixture.Database;

            (await db.ScalarAsync<string>($"select \"Json\"::text from \"Archive\" where \"Id\" = {fixture.ArchiveId}"))
                .Should().Contain("\"AccountId\": \"ZzTestAcc\"").And.Contain("12.34");

            (await db.ScalarAsync<double>(
                    $"select \"ResponseElevation\" from \"Archive\" where \"Id\" = {fixture.ArchiveId}"))
                .Should().Be(2.5);

            (await db.ScalarAsync<int>(
                    $"select \"ActivationRuleCount\" from \"Archive\" where \"Id\" = {fixture.ArchiveId}"))
                .Should().Be(3);

            (await db.ScalarAsync<string>(
                    $"select \"EntityAnalysisModelInstanceEntryGuid\"::text from \"Archive\" where \"Id\" = {fixture.ArchiveId}"))
                .Should().Be(fixture.ArchiveGuid.ToString());
        }

        [Fact]
        public async Task TheArchiveKeyRowsOfTheArchiveSurviveAsync()
        {
            (await fixture.Database.ScalarAsync<int>(
                    $"select count(*) from \"ArchiveKey\" where \"EntityAnalysisModelInstanceEntryGuid\" = '{fixture.ArchiveGuid}'"))
                .Should().BeGreaterThanOrEqualTo(2);

            (await fixture.Database.ScalarAsync<string>(
                    $"select \"KeyValueString\" from \"ArchiveKey\" where \"EntityAnalysisModelInstanceEntryGuid\" = '{fixture.ArchiveGuid}' and \"Key\" = 'AccountId'"))
                .Should().Be("ZzTestAcc");
        }

        [Fact]
        public async Task TheCaseItsEventsNoteAndFileBytesSurviveAsync()
        {
            var db = fixture.Database;

            (await db.ScalarAsync<int>($"select \"ClosedStatusId\" from \"Case\" where \"Id\" = {fixture.CaseId}"))
                .Should().Be(1);
            (await db.ScalarAsync<int>($"select count(*) from \"CaseEvent\" where \"CaseId\" = {fixture.CaseId}"))
                .Should().Be(2);
            (await db.ScalarAsync<string>($"select \"Note\" from \"CaseNote\" where \"CaseId\" = {fixture.CaseId}"))
                .Should().Be(MasterUpgradeFixture.CaseNoteText);
            (await db.ScalarAsync<string>(
                    $"select encode(\"Object\", 'hex') from \"CaseFile\" where \"CaseId\" = {fixture.CaseId}"))
                .Should().Be(MasterUpgradeFixture.CaseFileHex);
        }

        [Fact]
        public async Task RunningTheMigrationsAgainChangesNoOperationalRowAndDuplicatesNoVersionAsync()
        {
            const string digest = """
                                  select md5(string_agg(x, '|' order by x)) from (
                                    select a::text as x from "Archive" a
                                    union all select k::text from "ArchiveKey" k
                                    union all select c::text from "Case" c
                                    union all select e::text from "CaseEvent" e
                                    union all select n::text from "CaseNote" n
                                    union all select ea::text from "EntityApproval" ea
                                    union all select u::text from "UserRegistry" u) d
                                  """;

            var before = await fixture.Database.ScalarAsync<string>(digest);

            await fixture.Database.MigrateAsync();

            (await fixture.Database.ScalarAsync<string>(digest)).Should().Be(before);

            (await fixture.Database.ScalarAsync<int>(
                    "select count(*) from (select \"Version\" from \"VersionInfo\" group by \"Version\" having count(*) > 1) d"))
                .Should().Be(0);
        }
    }
}