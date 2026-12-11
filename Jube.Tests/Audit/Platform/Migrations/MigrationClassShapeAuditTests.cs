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
using System.Reflection;
using FluentAssertions;
using FluentMigrator;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class MigrationClassShapeAuditTests
    {
        private static System.Type[] MigrationTypes()
        {
            return [.. Assembly.Load("Jube.Migrations").GetTypes()
                .Where(t => t.GetCustomAttribute<MigrationAttribute>() != null)];
        }

        [Fact]
        public void EveryMigrationIsConcreteAndDeclaresItsOwnUpBody()
        {
            var offenders = MigrationTypes()
                .Where(t => t.IsAbstract || t.GetMethod("Up", BindingFlags.Public | BindingFlags.Instance
                    | BindingFlags.DeclaredOnly) == null)
                .Select(t => t.Name).ToList();

            offenders.Should().BeEmpty();
        }

        [Fact]
        public void TheSevenBranchMigrationsRunInTheDeclaredOrder()
        {
            var branch = MigrationTypes().Where(t => t.Namespace == "Jube.Migrations.Branches.VueVapor")
                .Select(t => (t.GetCustomAttribute<MigrationAttribute>()!.Version, t.Name))
                .OrderBy(o => o.Version).ToList();

            branch.Should().Equal(
                (2026120212000000L, "DatabaseMigration"),
                (2026120212000050L, "EscapeStoredNamesAsTokens"),
                (2026120212000100L, "SeedDemonstration"),
                (2026120212000200L, "WriteArchiveKeyHistoryAndMakeKeysUnique"),
                (2026120212000300L, "BuildIndexesConcurrently"),
                (2026120212000400L, "MovePayloadHashFieldsToTopLevelKeys"),
                (2026120212000500L, "MoveInvokeIdempotencyHashFieldsToTopLevelKeys"));
        }
    }
}
