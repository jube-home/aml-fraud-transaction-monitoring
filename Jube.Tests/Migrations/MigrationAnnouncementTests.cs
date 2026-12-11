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
using Jube.Migrations.Announcements;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class MigrationAnnouncementTests
    {
        [Fact]
        public void EveryMigrationAnnouncesItself()
        {
            var silent = typeof(AnnouncedMigration).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && t.GetCustomAttribute<MigrationAttribute>() != null)
                .Where(t => !typeof(AnnouncedMigration).IsAssignableFrom(t))
                .Select(t => t.FullName);

            silent.Should().BeEmpty();
        }
    }
}
