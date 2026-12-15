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

namespace Jube.App.Code
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Jube.Service.Query.GridModel;
    using Microsoft.OpenApi.Any;
    using Microsoft.OpenApi.Models;
    using Swashbuckle.AspNetCore.SwaggerGen;

    public class SortParameterOperationFilter(GridModelRegistry registry) : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.Parameters == null)
            {
                return;
            }

            var segments = (context.ApiDescription.RelativePath ?? string.Empty)
                .Split('/', StringSplitOptions.RemoveEmptyEntries);

            foreach (var parameter in operation.Parameters.Where(p => p.In == ParameterLocation.Query))
            {
                if (parameter.Name.Equals("sortDirection", StringComparison.OrdinalIgnoreCase))
                {
                    Offer(parameter, ["desc", "asc"]);
                }
                else if (parameter.Name.Equals("sortField", StringComparison.OrdinalIgnoreCase)
                         && segments.Length == 2 && registry.TryGet(segments[1], out var model) && model != null)
                {
                    Offer(parameter, SortFields(model.SortField,
                        model.Columns.Where(column => column.Sortable).Select(column => column.Field)));
                }
            }
        }

        public static IReadOnlyList<string> SortFields(string first, IEnumerable<string> sortable)
        {
            var fields = sortable.ToList();

            return fields.Remove(first) ? [first, .. fields] : fields;
        }

        private static void Offer(OpenApiParameter parameter, IReadOnlyList<string> values)
        {
            parameter.Schema = new OpenApiSchema
            {
                Type = "string",
                Enum = [.. values.Select(IOpenApiAny (value) => new OpenApiString(value))]
            };

            if (values.Count > 0)
            {
                parameter.Example = new OpenApiString(values[0]);
            }
        }
    }
}
