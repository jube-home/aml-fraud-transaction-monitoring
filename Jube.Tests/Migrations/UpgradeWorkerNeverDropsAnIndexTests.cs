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

using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Test.Rag;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class UpgradeWorkerNeverDropsAnIndexTests
    {
        [Fact]
        public void NoSourceOfTheArchiveKeyUpgradeDropsAnIndex()
        {
            var directory = Path.Combine(CommittedCorpus.RepositoryRoot(), "Jube.Migrations", "ArchiveKeyUpgrade");
            var sources = Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories);

            sources.Should().NotBeEmpty();

            sources.Where(f => File.ReadAllText(f).Contains("DROP INDEX", System.StringComparison.OrdinalIgnoreCase))
                .Select(Path.GetFileName).Should().BeEmpty();
        }
    }
}
