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
using System.Collections.Generic;
using System.Linq;
using Jube.App.Wire;
using Jube.Dto.Query.WireSchema;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

namespace Jube.Test.App.Wire.Models
{
    public sealed class WireGoldenCorpusCatalogue
    {
        private WireGoldenCorpusCatalogue(WireTypeRegistry registry, WireSchemaDto schema,
            SortedDictionary<string, Type> requestTypes, List<string> couldNotMap)
        {
            Registry = registry;
            Schema = schema;
            RequestTypes = requestTypes;
            CouldNotMap = couldNotMap;
        }

        public WireTypeRegistry Registry { get; }

        public WireSchemaDto Schema { get; }

        public SortedDictionary<string, Type> RequestTypes { get; }

        public List<string> CouldNotMap { get; }

        public static WireGoldenCorpusCatalogue Build()
        {
            var couldNotMap = new List<string>();
            var app = WireEndpointCatalogue.Map(couldNotMap);
            var sources = ((IEndpointRouteBuilder)app).DataSources;
            var registry = new WireTypeRegistry();
            registry.Attach(sources);
            var schema = registry.GetSchema();
            var routeShapes = schema.Routes.Select(route => route.Shape).ToHashSet(StringComparer.Ordinal);
            var requestTypes = new SortedDictionary<string, Type>(StringComparer.Ordinal);

            foreach (var endpoint in sources.SelectMany(source => source.Endpoints))
            {
                var type = endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType;

                if (type != null && registry.ShapeOf(type) is { } shape && routeShapes.Contains(shape))
                {
                    requestTypes.TryAdd(shape, type);
                }
            }

            return new WireGoldenCorpusCatalogue(registry, schema, requestTypes, couldNotMap);
        }
    }
}
