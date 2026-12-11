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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.EndpointCatalogue;
using Xunit;

namespace Jube.Test.Documentation
{
    [Trait("Category", "Unit")]
    public sealed class VueProtocolsDocumentationTests
    {
        private static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "docs")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        private static string Page()
        {
            return File.ReadAllText(Path.Combine(Root(), "docs", "Developers", "VueProtocols", "index.md"));
        }

        [Fact]
        public void EveryFileThePageNamesExists()
        {
            var files = Regex.Matches(Page(), @"`(Jube\.[A-Za-z.]+/[^`\s]+)`")
                .Select(match => match.Groups[1].Value)
                .Distinct()
                .ToList();

            files.Should().HaveCountGreaterThan(25);

            files.Where(file => !File.Exists(Path.Combine(Root(), file))).Should().BeEmpty();
        }

        [Fact]
        public void EveryRouteThePageNamesIsServed()
        {
            var routes = Regex.Matches(Page(), @"`GET (/api/[A-Za-z/{}]+)`")
                .Select(match => match.Groups[1].Value)
                .Distinct()
                .ToList();

            routes.Should().Contain(["/api/WireSchema", "/api/FormModel", "/api/GridModel/{area}", "/api/Me"]);

            routes.Where(route => !EndpointCatalogue.Instance.Has("GET", route)).Should().BeEmpty();
        }

        [Fact]
        public void TheRoutesThatWereRemovedAreNotServed()
        {
            EndpointCatalogue.Instance.Has("GET", "/api/WireSchema/Head").Should().BeFalse();
            EndpointCatalogue.Instance.Has("GET", "/api/WireSchema/Shapes").Should().BeFalse();
            EndpointCatalogue.Instance.Has("GET", "/api/FormModel/{area}").Should().BeFalse();
        }
    }
}
