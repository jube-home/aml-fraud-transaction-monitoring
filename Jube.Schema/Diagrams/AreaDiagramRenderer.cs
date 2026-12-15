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
using Jube.Schema.Diagrams.Models;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Diagrams
{
    public static class AreaDiagramRenderer
    {
        public const int LeavingCap = 40;

        public static string Render(SchemaArea area, IReadOnlyCollection<string> members, RelationshipGraph graph,
            int leavingCap = LeavingCap)
        {
            var inside = members.ToHashSet(StringComparer.Ordinal);

            var touching = graph.Relationships
                .Where(r => inside.Contains(r.ChildTable) || inside.Contains(r.ParentTable))
                .ToList();

            var within = touching.Where(r => inside.Contains(r.ChildTable) && inside.Contains(r.ParentTable)).ToList();

            var leaving = touching.Where(r => !inside.Contains(r.ChildTable) || !inside.Contains(r.ParentTable))
                .OrderBy(r => r.Origin).ThenBy(r => r.ChildTable, StringComparer.Ordinal)
                .ThenBy(r => r.ParentTable, StringComparer.Ordinal)
                .ThenBy(r => string.Join(",", r.ChildColumns), StringComparer.Ordinal).ToList();

            var drawnLeaving = leaving.Take(leavingCap).ToList();
            var links = within.Concat(drawnLeaving).ToList();

            var outside = drawnLeaving.SelectMany(l => new[] { l.ChildTable, l.ParentTable })
                .Where(t => !inside.Contains(t)).Distinct(StringComparer.Ordinal)
                .OrderBy(t => t, StringComparer.Ordinal).ToList();

            var entities = members.Concat(outside).OrderBy(t => t, StringComparer.Ordinal)
                .Select(t => ErdEntities.Bare(graph, t)).ToList();

            var body = new StringBuilder();

            body.Append(
                $"The diagram of the {area.Title} area shows its {MarkdownText.Plural(members.Count, "table")}, " +
                $"the {MarkdownText.Plural(within.Count, "join")} between them and ");

            body.Append(leaving.Count == 0
                ? "no join that leaves the area. "
                : leaving.Count <= leavingCap
                    ? $"the {MarkdownText.Plural(leaving.Count, "join")} that leave the area, each ending at a table of " +
                      "another area. "
                    : $"{drawnLeaving.Count} of the {leaving.Count} joins that leave the area, those joined by a declared " +
                      "foreign key first and then in name order, each ending at a table of another area. ");

            body.Append("A table that is not in the table list above belongs to another area. ");
            body.Append(DiagramNotes.LineStyles.Replace(
                " Each line is labelled with the columns joined and where the join comes from.",
                " Each line is labelled with where the join comes from, and the columns are in the list of joins above.",
                StringComparison.Ordinal)).Append("\n\n");

            body.Append(MermaidWriter.Write(new ErdDiagram([.. entities], [.. ErdLinks.Create(links, graph, false)])))
                .Append("\n\n");

            if (leaving.Count > leavingCap)
            {
                body.Append(
                    $"The diagram does not draw the other {MarkdownText.Plural(leaving.Count - drawnLeaving.Count, "join")} " +
                    $"that leave the {area.Title} area. Every one of them is in the list of joins above.\n\n");
            }

            body.Append(DiagramNotes.For(members.Concat(outside), graph));

            return body.ToString();
        }
    }
}