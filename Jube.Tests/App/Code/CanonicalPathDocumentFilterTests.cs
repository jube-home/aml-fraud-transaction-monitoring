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
using Jube.App.Code;
using Microsoft.OpenApi.Models;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    public sealed class CanonicalPathDocumentFilterTests
    {
        private static OpenApiPathItem Item(OperationType method, string id)
        {
            return new OpenApiPathItem
            {
                Operations = { [method] = new OpenApiOperation { OperationId = id } }
            };
        }

        [Fact]
        public void APathPublishedWithATrailingSlashIsPublishedWithoutItAndEveryOtherPathIsLeftAsItIs()
        {
            var document = new OpenApiDocument
            {
                Paths = new OpenApiPaths
                {
                    ["/api/Thing/"] = Item(OperationType.Get, "list"),
                    ["/api/Thing/{id}"] = Item(OperationType.Get, "one"),
                    ["/"] = Item(OperationType.Get, "root")
                }
            };

            new CanonicalPathDocumentFilter().Apply(document, null!);

            document.Paths.Keys.Should().BeEquivalentTo("/api/Thing", "/api/Thing/{id}", "/");
            document.Paths["/api/Thing"].Operations[OperationType.Get].OperationId.Should().Be("list");
        }

        [Fact]
        public void APathPublishedBothWaysKeepsTheOperationsOfBothUnderTheOneWithoutTheSlash()
        {
            var document = new OpenApiDocument
            {
                Paths = new OpenApiPaths
                {
                    ["/api/Thing"] = Item(OperationType.Get, "list"),
                    ["/api/Thing/"] = Item(OperationType.Post, "create")
                }
            };

            new CanonicalPathDocumentFilter().Apply(document, null!);

            document.Paths.Keys.Should().Equal("/api/Thing");
            document.Paths["/api/Thing"].Operations.Keys.OrderBy(k => k).Should()
                .Equal(OperationType.Get, OperationType.Post);
        }
    }
}
