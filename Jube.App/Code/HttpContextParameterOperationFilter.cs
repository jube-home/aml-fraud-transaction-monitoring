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
    using System.Text.RegularExpressions;
    using Jube.App.Code.Models;
    using Microsoft.OpenApi.Models;
    using Swashbuckle.AspNetCore.SwaggerGen;

    public class HttpContextParameterOperationFilter : IOperationFilter
    {
        private static readonly Regex routeParameter = new(@"\{(?<name>\w+)(:(?<constraint>\w+))?\??\}",
            RegexOptions.Compiled);

        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            operation.Parameters ??= new List<OpenApiParameter>();

            var declared = operation.Parameters.Select(parameter => parameter.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (Match match in routeParameter.Matches(context.ApiDescription.RelativePath ?? string.Empty))
            {
                var name = match.Groups["name"].Value;

                if (!declared.Add(name))
                {
                    continue;
                }

                var isGuid = match.Groups["constraint"].Value == "guid"
                             || name.Equals("guid", StringComparison.OrdinalIgnoreCase);

                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = name,
                    In = ParameterLocation.Path,
                    Required = true,
                    Schema = isGuid
                        ? new OpenApiSchema { Type = "string", Format = "uuid" }
                        : new OpenApiSchema { Type = "string" }
                });
            }

            var body = context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<RequestBodyMetadata>()
                .FirstOrDefault();

            if (body != null && operation.RequestBody == null)
            {
                var schema = body.Type == typeof(object)
                    ? new OpenApiSchema { Type = "object" }
                    : context.SchemaGenerator.GenerateSchema(body.Type, context.SchemaRepository);

                operation.RequestBody = new OpenApiRequestBody
                {
                    Required = true,
                    Content = body.ContentTypes.ToDictionary(contentType => contentType,
                        _ => new OpenApiMediaType { Schema = schema })
                };
            }

            foreach (var query in context.ApiDescription.ActionDescriptor.EndpointMetadata
                         .OfType<QueryParameterMetadata>())
            {
                if (!declared.Add(query.Name))
                {
                    continue;
                }

                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = query.Name,
                    In = ParameterLocation.Query,
                    Required = false,
                    Description = query.Description,
                    Schema = new OpenApiSchema { Type = "string" }
                });
            }
        }
    }
}
