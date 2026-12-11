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
using Jube.Migrations.Branches.VueVapor;
using Jube.Migrations.Upgrade;
using Xunit;

namespace Jube.Test.Migrations.Upgrade
{
    [Trait("Category", "Unit")]
    public sealed class MigrationVersionsTests
    {
        [Fact]
        public void TheHighestDeclaredVersionIsTheNewestMigrationOfTheAssembly()
        {
            var declared = new[]
            {
                typeof(DatabaseMigration), typeof(EscapeStoredNamesAsTokens), typeof(SeedDemonstration), typeof(WriteArchiveKeyHistoryAndMakeKeysUnique),
                typeof(BuildIndexesConcurrently), typeof(MovePayloadHashFieldsToTopLevelKeys),
                typeof(MoveInvokeIdempotencyHashFieldsToTopLevelKeys)
            }.Select(MigrationVersions.Declared).ToList();

            declared.Should().OnlyContain(v => v > 0);
            MigrationVersions.HighestDeclared().Should().BeGreaterThanOrEqualTo(declared.Max());
            MigrationVersions.HighestDeclared()
                .Should().Be(MigrationVersions.HighestDeclared(typeof(DatabaseMigration).Assembly));
        }

        [Fact]
        public void AnAssemblyWithNoMigrationsDeclaresNothing()
        {
            MigrationVersions.HighestDeclared(typeof(string).Assembly).Should().Be(0);
        }

        [Fact]
        public void VersionTwoIsTheDatabaseMigration()
        {
            MigrationVersions.VersionTwo.Should().Be(2026120212000000);
            MigrationVersions.HighestDeclared().Should().BeGreaterThanOrEqualTo(MigrationVersions.VersionTwo);
        }
    }
}
