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

using System.Collections.Immutable;
using Jube.Schema.Diagrams;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships;
using Jube.Schema.Rendering.Exceptions;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Rendering
{
    public static class SchemaPageBuilder
    {
        public static bool IsRendered(JoinedRelation joined)
        {
            return joined.Relation.Kind != RelationKind.Partition;
        }

        public static ImmutableArray<GeneratedPage> Build(JoinedSchema joined)
        {
            var tables = joined.Relations.Where(IsRendered).ToList();
            var names = tables.Select(t => t.Relation.Name).ToHashSet(StringComparer.Ordinal);

            var children = joined.Relations.Where(r => r.Relation.Kind == RelationKind.Partition)
                .GroupBy(r => r.Relation.PartitionOf!, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(r => r.Relation).ToList(), StringComparer.Ordinal);

            var relationships = RelationshipCatalogue.Build(joined)
                .Where(r => names.Contains(r.ChildTable) && names.Contains(r.ParentTable)).ToList();

            var graph = RelationshipGraph.From(tables, [.. relationships]);

            var byArea = tables.GroupBy(t => SchemaAreas.For(t.Relation.Name))
                .ToDictionary(g => g.Key,
                    g => (IReadOnlyList<JoinedRelation>)[.. g.OrderBy(t => t.Relation.Name, StringComparer.Ordinal)]);

            var pages = new List<GeneratedPage>();

            foreach (var (area, members) in byArea)
            {
                pages.Add(AreaPageRenderer.Render(area, members, relationships, graph));

                pages.AddRange(members.Select(table =>
                {
                    var name = table.Relation.Name;

                    return TablePageRenderer.Render(table, area,
                        children.GetValueOrDefault(name) ?? [],
                        [.. relationships.Where(r => r.ChildTable == name || r.ParentTable == name)], graph);
                }));
            }

            var areas = SchemaAreas.WithOther.Where(byArea.ContainsKey)
                .Select(a => (a, byArea[a])).ToList();

            pages.Add(OverviewPageRenderer.Render(areas, relationships, joined.Description.Schemas,
                joined.Description.Extensions,
                tables.Sum(t => t.Relation.Columns.Length)));

            var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var duplicate = pages.FirstOrDefault(page => !seen.TryAdd(page.Path, page.Path));

            if (duplicate != null)
            {
                throw new UnrenderableSchemaException(
                    $"Two pages would share the path {duplicate.Path} once case is ignored, which a case-insensitive file system cannot hold.");
            }

            return [.. pages.OrderBy(p => p.Path, StringComparer.Ordinal)];
        }
    }
}