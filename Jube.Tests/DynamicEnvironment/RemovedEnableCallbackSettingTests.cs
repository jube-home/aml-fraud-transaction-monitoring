/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Xunit;

namespace Jube.Test.DynamicEnvironment
{
    [Trait("Category", "Convention")]
    public sealed class RemovedEnableCallbackSettingTests
    {
        private static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            directory.Should().NotBeNull();

            return directory!.FullName;
        }

        [Fact]
        public void TheApplicationHasNoDefaultForEnableCallback()
        {
            new Jube.DynamicEnvironment.DynamicEnvironment().AppSettings("EnableCallback").Should().BeNull();
        }

        [Theory]
        [InlineData("Jube.Cluster/docker-compose.yml")]
        [InlineData("Jube.Cluster/docker-compose.redis.yml")]
        [InlineData("Jube.Helm/values.yaml")]
        public void NoDeploymentFileSetsEnableCallback(string relative)
        {
            File.ReadAllLines(Path.Combine(Root(), relative))
                .Where(line => line.Contains("EnableCallback", StringComparison.Ordinal)).Should().BeEmpty();
        }

        [Fact]
        public void NoSourceFileReadsEnableCallback()
        {
            var root = Root();

            var readers = new[] { "Jube.Engine", "Jube.App", "Jube.Service", "Jube.DynamicEnvironment" }
                .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root, project), "*.cs",
                    SearchOption.AllDirectories))
                .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                               && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .Where(file => File.ReadAllText(file).Contains("\"EnableCallback\"", StringComparison.Ordinal))
                .ToList();

            readers.Should().BeEmpty();
        }
    }
}
