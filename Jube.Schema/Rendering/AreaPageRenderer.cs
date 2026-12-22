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
    public static class AreaPageRenderer
    {
        public static GeneratedPage Render(SchemaArea area, IReadOnlyList<JoinedRelation> tables,
            IReadOnlyList<SchemaRelationship> relationships, RelationshipGraph graph)
        {
            var names = tables.Select(t => t.Relation.Name).ToHashSet(StringComparer.Ordinal);
            var body = new StringBuilder();

            body.Append($"\n# {area.Title} Tables\n\n");

            body.Append(
                $"{area.Description} The {area.Title} area of the database schema has {MarkdownText.Plural(tables.Count, "table")}.\n\n");

            body.Append($"## {area.Title} table list\n\n");

            foreach (var table in tables.OrderBy(t => t.Relation.Name, StringComparer.Ordinal))
            {
                var sentence = MarkdownText.FirstSentence(table.Relation.Comment);

                body.Append(
                    $"- [{TablePageRenderer.N(table.Relation.Name)}]({PagePath.FileName(table.Relation.Name)}.md)");

                body.Append(sentence.Length == 0 ? "\n" : ": " + MarkdownText.Escape(sentence) + "\n");
            }

            body.Append($"\n## {area.Title} joins\n\n");

            var inArea = relationships.Where(r => names.Contains(r.ChildTable) || names.Contains(r.ParentTable))
                .ToList();

            if (inArea.Count == 0)
            {
                body.Append($"No table of the {area.Title} area has a declared, mapped or by name relationship.\n\n");
            }
            else
            {
                body.Append(
                    $"Every declared, mapped or by name join that has a table of the {area.Title} area at either end, " +
                    "child table first:\n\n");
                body.Append(MarkdownText.Fence("text",
                        string.Join("\n", inArea.Select(r => TablePageRenderer.Line(r, graph.Denied)))))
                    .Append("\n\n");
            }

            body.Append(AreaDiagramRenderer.Render(area, [.. names], graph));
            body.Append("Back to the [database schema overview](../index.md).\n");

            var content =
                FrontMatter.Build(area.Title + " Tables", FrontMatter.OverviewTitle, null, area.NavOrder, true) +
                MarkdownText.ProtectFromLiquid(body.ToString());

            return new GeneratedPage(PagePath.Area(area.Directory), content);
        }
    }
}