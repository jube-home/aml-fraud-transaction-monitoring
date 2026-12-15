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
    using System.Linq;
    using Microsoft.OpenApi.Models;
    using Swashbuckle.AspNetCore.SwaggerGen;

    public class CanonicalPathDocumentFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            var canonical = new OpenApiPaths();

            foreach (var (path, item) in swaggerDoc.Paths)
            {
                var key = Canonical(path);

                if (!canonical.TryGetValue(key, out var existing))
                {
                    canonical[key] = item;

                    continue;
                }

                foreach (var (method, operation) in item.Operations.Where(o => !existing.Operations.ContainsKey(o.Key)))
                {
                    existing.Operations[method] = operation;
                }
            }

            swaggerDoc.Paths = canonical;
        }

        public static string Canonical(string path)
        {
            return path.Length > 1 && path.EndsWith('/') ? path.TrimEnd('/') : path;
        }
    }
}
