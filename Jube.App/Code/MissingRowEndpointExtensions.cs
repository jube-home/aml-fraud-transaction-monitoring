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
using System.Threading.Tasks;
using Jube.App.Code.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;

namespace Jube.App.Code
{
    public static class MissingRowEndpointExtensions
    {
        extension(RouteGroupBuilder builder)
        {
            public RouteGroupBuilder NotFoundForMissingRow()
            {
                builder.AddEndpointFilter(NotFoundForMissingRowAsync);

                ((IEndpointConventionBuilder)builder).Finally(endpointBuilder =>
                {
                    if (endpointBuilder is RouteEndpointBuilder routeEndpointBuilder
                        && IsRowLookup(routeEndpointBuilder.RoutePattern, routeEndpointBuilder.Metadata))
                    {
                        endpointBuilder.Metadata.Add(new ProducesResponseTypeMetadata(StatusCodes.Status404NotFound));
                    }
                });

                return builder;
            }
        }

        extension<TBuilder>(TBuilder builder) where TBuilder : IEndpointConventionBuilder
        {
            public TBuilder AllowMissingRow()
            {
                return builder.WithMetadata(new AllowMissingRowMetadata());
            }
        }

        private static async ValueTask<object> NotFoundForMissingRowAsync(EndpointFilterInvocationContext context,
            EndpointFilterDelegate next)
        {
            var result = await next(context);

            if (result is IValueHttpResult { Value: null } and IStatusCodeHttpResult
                {
                    StatusCode: StatusCodes.Status200OK
                }
                && context.HttpContext.GetEndpoint() is RouteEndpoint endpoint
                && IsRowLookup(endpoint.RoutePattern, endpoint.Metadata))
            {
                return TypedResults.NotFound();
            }

            return result;
        }

        private static bool IsRowLookup(RoutePattern routePattern, IEnumerable<object> metadata)
        {
            if (routePattern.Parameters.Count != 1)
            {
                return false;
            }

            var get = false;

            foreach (var item in metadata)
            {
                switch (item)
                {
                    case AllowMissingRowMetadata:
                        return false;
                    case HttpMethodMetadata httpMethodMetadata
                        when httpMethodMetadata.HttpMethods.Any(HttpMethods.IsGet):
                        get = true;
                        break;
                }
            }

            return get;
        }
    }
}