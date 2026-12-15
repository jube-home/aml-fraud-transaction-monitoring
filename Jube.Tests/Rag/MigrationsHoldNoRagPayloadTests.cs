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

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Jube.Migrations.Branches.AskJooby;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class MigrationsHoldNoRagPayloadTests
    {
        private static readonly Assembly migrations = typeof(CreateAskJoobyChatTables).Assembly;

        [Fact]
        public void TheMigrationsAssemblyHoldsNoEmbeddedMessagePackPayload()
        {
            migrations.GetManifestResourceNames()
                .Should().NotContain(n => n.EndsWith(".msgpack", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void TheMigrationsAssemblyIsSmallBecauseNothingBulkyIsEmbeddedInIt()
        {
            var resourceBytes = migrations.GetManifestResourceNames()
                .Sum(n => migrations.GetManifestResourceStream(n)!.Length);

            resourceBytes.Should().BeLessThan(10 * 1024 * 1024);
        }

        [Fact]
        public void NoMigrationLoadsTheRagCorpusAndTheLegacyLoaderTypesAreGone()
        {
            migrations.GetTypes().Select(t => t.Name)
                .Should().NotContain(n => n.StartsWith("RagPayload", StringComparison.Ordinal)
                                          || n.StartsWith("Rag20261018085935", StringComparison.Ordinal));
        }

        [Fact]
        public void NoPayloadFileRemainsUnderTheMigrationsSources()
        {
            var folder = Path.Combine(CommittedCorpus.RepositoryRoot(), "Jube.Migrations");

            Directory.EnumerateFiles(folder, "*.msgpack", SearchOption.AllDirectories)
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)
                            && !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
                .Should().BeEmpty();
        }

        [Fact]
        public void TheRagLibraryDoesNotReferenceTheMigrationsProject()
        {
            var project =
                File.ReadAllText(Path.Combine(CommittedCorpus.RepositoryRoot(), "Jube.Rag", "Jube.Rag.csproj"));

            project.Should().NotContain("Jube.Migrations");
        }
    }
}