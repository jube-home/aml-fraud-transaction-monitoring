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
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class MasterMigrationVersionsParityTests
    {
        private const long RemovedVersion = 20261018085935L;

        private static (long Version, string ClassName)[] Current()
        {
            return
            [
                .. Assembly.Load("Jube.Migrations").GetTypes()
                    .Select(t => (Type: t, Attribute: t.GetCustomAttribute<MigrationAttribute>()))
                    .Where(p => p.Attribute != null)
                    .Select(p => (p.Attribute!.Version, p.Type.Name))
            ];
        }

        [Fact]
        public void EveryMasterMigrationIsStillPresentWithTheSameClassNameExceptTheRemovedRagMigration()
        {
            var current = Current().ToDictionary(c => c.Version, c => c.ClassName);

            var missing = MasterMigrationVersions.All
                .Where(m => !current.TryGetValue(m.Version, out var name) || name != m.ClassName)
                .Select(m => $"{m.Version} {m.ClassName}")
                .ToList();

            missing.Should().BeEquivalentTo($"{RemovedVersion} Rag20261018085935");
        }

        [Fact]
        public void MigrationVersionsAreUnique()
        {
            Current().GroupBy(c => c.Version).Where(g => g.Count() > 1).Select(g => g.Key).Should().BeEmpty();
        }
    }
}