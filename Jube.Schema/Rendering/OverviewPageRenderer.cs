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

using System.Text;
using Jube.Schema.Diagrams;
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships.Models;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Rendering
{
    public static class OverviewPageRenderer
    {
        public static GeneratedPage Render(IReadOnlyList<(SchemaArea Area, IReadOnlyList<JoinedRelation> Tables)> areas,
            IReadOnlyList<SchemaRelationship> relationships, IReadOnlyList<string> schemas,
            IReadOnlyList<string> extensions,
            int columns)
        {
            var body = new StringBuilder();
            var tableCount = areas.Sum(a => a.Tables.Count);

            body.Append("\n# Database Schema\n\n");

            body.Append(
                $"The Jube database schema has {MarkdownText.Plural(tableCount, "table")} and {MarkdownText.Plural(columns, "column")}, grouped into " +
                $"{MarkdownText.Plural(areas.Count, "area")}. Each table has its own page holding the table definition as SQL with " +
                "every column description beside its column, its indexes, the joins that connect it to other " +
                "tables and the class that maps it.\n\n");

            body.Append(
                "These pages are inferred from the mapped classes in `Jube.Data/Poco`, which state the schema exactly, when " +
                "Jube.App is built, and are never edited by hand. Join lines are labelled declared when a " +
                "foreign key states them, mapped in code when only an association on a mapped class does, and by name " +
                "when only the name of an integer column that matches a table does. A join whose direction the keys " +
                "do not show carries no cardinality.\n\n");

            body.Append("## Database Schema areas\n\n");

            foreach (var (area, tables) in areas)
            {
                body.Append(
                    $"- [{area.Title} Tables]({area.Directory}/index.md), {MarkdownText.Plural(tables.Count, "table")}: {area.Description}\n");
            }

            var areaOf = areas.SelectMany(a => a.Tables.Select(t => (t.Relation.Name, a.Area.Title)))
                .ToDictionary(x => x.Name, x => x.Title, StringComparer.Ordinal);

            var crossing = relationships
                .Where(r => areaOf.TryGetValue(r.ChildTable, out var childArea) &&
                            areaOf.TryGetValue(r.ParentTable, out var parentArea) && childArea != parentArea)
                .GroupBy(r => (Child: areaOf[r.ChildTable], Parent: areaOf[r.ParentTable]))
                .OrderBy(g => g.Key.Child, StringComparer.Ordinal).ThenBy(g => g.Key.Parent, StringComparer.Ordinal)
                .ToList();

            body.Append("\n## Database Schema joins between areas\n\n");

            if (crossing.Count == 0)
            {
                body.Append("No join crosses from one area to another.\n\n");
            }
            else
            {
                body.Append("The number of joins from a child table in one area to a parent table " +
                            "in another:\n\n");
                body.Append(MarkdownText.Fence("text",
                        string.Join("\n", crossing.Select(g => $"{g.Key.Child} to {g.Key.Parent}: {g.Count()}"))))
                    .Append("\n\n");
            }

            var setup = schemas.Where(x => x != "public")
                .Select(x => $"CREATE SCHEMA IF NOT EXISTS {SqlSyntax.Identifier(x)};")
                .Concat(extensions.Select(e => $"CREATE EXTENSION IF NOT EXISTS {SqlSyntax.Identifier(e)};")).ToList();

            if (setup.Count > 0)
            {
                body.Append("## Database Schema extensions and schemas\n\n");
                body.Append("The schema needs these Postgres extensions and schemas besides the public schema:\n\n");
                body.Append(MarkdownText.Fence("sql", string.Join("\n", setup))).Append("\n\n");
            }

            body.Append(OverviewDiagramRenderer.Render(
                [.. areas.Select(a => (a.Area, (IReadOnlyList<string>)[.. a.Tables.Select(t => t.Relation.Name)]))],
                relationships));

            var content = FrontMatter.Build(FrontMatter.OverviewTitle, null, null, FrontMatter.OverviewNavOrder, true) +
                          MarkdownText.ProtectFromLiquid(body.ToString());

            return new GeneratedPage(PagePath.Overview, content);
        }
    }
}