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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Service.Query.Graph;
using Xunit;

namespace Jube.Test.Service.Query.GraphEntityResolution
{
    [Trait("Category", "Service")]
    public sealed class GraphEntityMatchReadPermissionTests
    {
        [Fact]
        public void EveryPermissionThatRevealsTheEntityResolutionCardCanReadTheMatches()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            directory.Should().NotBeNull();

            var roots = File.ReadAllText(Path.Combine(directory!.FullName, "Jube.App", "Vue", "src", "graph",
                "adminRoots.ts"));

            var card = Regex.Match(roots, @"id: 'resolution',.*?permissions: \[([0-9, ]+)\]", RegexOptions.Singleline);

            card.Success.Should().BeTrue();

            var revealing = card.Groups[1].Value
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse).ToList();

            revealing.Should().Contain(51);
            revealing.Should()
                .OnlyContain(permission => GraphEntityMatchService.RequiredPermissions.Contains(permission));
        }
    }
}