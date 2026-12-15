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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.App.Code;
using Jube.Dto.Forms;
using Jube.Service.Query.GridModel;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    public sealed class SortParameterOperationFilterTests
    {
        private static readonly GridModelRegistry registry =
            GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly);

        private static OpenApiOperation Described(string relativePath)
        {
            var operation = new OpenApiOperation
            {
                Parameters =
                [
                    Query("sortField"),
                    Query("sortDirection"),
                    Query("search")
                ]
            };

            new SortParameterOperationFilter(registry).Apply(operation,
                new OperationFilterContext(new ApiDescription { RelativePath = relativePath }, null, null, null));

            return operation;
        }

        private static OpenApiParameter Query(string name)
        {
            return new OpenApiParameter
            {
                Name = name, In = ParameterLocation.Query, Schema = new OpenApiSchema { Type = "string" }
            };
        }

        private static List<string> Choices(OpenApiOperation operation, string name)
        {
            return
            [
                .. operation.Parameters.Single(p => p.Name == name).Schema.Enum.Cast<OpenApiString>()
                    .Select(v => v.Value)
            ];
        }

        private static string Example(OpenApiOperation operation, string name)
        {
            return ((OpenApiString)operation.Parameters.Single(p => p.Name == name).Example).Value;
        }

        [Fact]
        public void TheSortOfAListIsPublishedAsTheColumnsItsGridSortsByWithTheDefaultFirstAndTheTwoDirections()
        {
            registry.TryGet("WafAttack", out var model).Should().BeTrue();

            var operation = Described("api/WafAttack");
            var fields = Choices(operation, "sortField");

            fields[0].Should().Be(model!.SortField);
            fields.Should()
                .BeEquivalentTo(model.Columns.Where(column => column.Sortable).Select(column => column.Field));
            Choices(operation, "sortDirection").Should().Equal("desc", "asc");
            Example(operation, "sortField").Should().Be(model.SortField);
            Example(operation, "sortDirection").Should().Be("desc");
            operation.Parameters.Single(p => p.Name == "search").Schema.Enum.Should().BeEmpty();
            operation.Parameters.Single(p => p.Name == "search").Example.Should().BeNull();
        }

        [Fact]
        public void APathThatIsNotTheListOfAGridKeepsItsSortFieldFreeAndStillPublishesTheTwoDirections()
        {
            var operation = Described("api/NoSuchArea");

            operation.Parameters.Single(p => p.Name == "sortField").Schema.Enum.Should().BeEmpty();
            operation.Parameters.Single(p => p.Name == "sortField").Example.Should().BeNull();
            Choices(operation, "sortDirection").Should().Equal("desc", "asc");
        }
    }
}