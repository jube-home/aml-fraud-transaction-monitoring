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
using FluentAssertions;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class NoDirectoryClientConventionTests
    {
        private static readonly string[] directoryClients =
        [
            "System.DirectoryServices", "Novell.Directory", "LdapConnection", "DirectorySearcher", "DirectoryEntry"
        ];

        private static bool Built(string path)
        {
            var separator = Path.DirectorySeparatorChar;

            return path.Contains($"{separator}obj{separator}") || path.Contains($"{separator}bin{separator}")
                                                               || path.Contains($"{separator}node_modules{separator}")
                                                               || path.Contains($"{separator}Jube.Tests{separator}");
        }

        [Fact]
        public void NoProjectReferencesADirectoryClientAndNoSourceUsesOne()
        {
            var root = PenTestPaths.RepositoryRoot;

            var offenders = Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
                .Concat(Directory.EnumerateDirectories(root, "Jube.*")
                    .SelectMany(project => Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)))
                .Where(path => !Built(path))
                .Where(path => directoryClients.Any(client =>
                    File.ReadAllText(path).Contains(client, StringComparison.Ordinal)))
                .Select(path => Path.GetRelativePath(root, path))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();

            offenders.Should().BeEmpty(
                "the application makes no directory query, which is why an LDAP injection alert on any of its parameters is a false positive; a project that starts to query a directory must have that acceptance reviewed");
        }
    }
}
