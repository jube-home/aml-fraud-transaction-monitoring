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

namespace Jube.Schema.Diagrams
{
    public static class TableDiagramRenderer
    {
        public static string Render(string table, RelationshipGraph graph, int cap = TableNeighbourhoods.Cap)
        {
            var hood = TableNeighbourhoods.For(table, graph, cap);

            if (hood.Links.Length == 0)
            {
                return string.Empty;
            }

            var name = TablePageRenderer.N(table);
            List<ErdEntity> entities =
            [
                ErdEntities.WithKeys(graph, table, hood.Links),
                .. hood.Drawn.Select(n => ErdEntities.WithKeys(graph, n,
                    hood.Links.Where(l => l.ChildTable == n || l.ParentTable == n), false))
            ];

            var body = new StringBuilder();

            body.Append(hood.Omitted == 0
                ? $"The diagram of the {name} table shows it with {MarkdownText.Plural(hood.Drawn.Length, "table")} " +
                  "it is directly related to. "
                : $"The diagram of the {name} table shows it with {hood.Drawn.Length} of the {hood.Related} tables " +
                  "it is directly related to, those joined by a declared foreign key first and then in name order. ");

            body.Append(DiagramNotes.LineStyles).Append("\n\n");

            body.Append(MermaidWriter.Write(new ErdDiagram([.. entities], [.. ErdLinks.Create(hood.Links, graph)])))
                .Append("\n\n");

            if (hood.Omitted > 0)
            {
                body.Append(
                    $"The diagram does not draw the other {MarkdownText.Plural(hood.Omitted, "related table")} " +
                    $"of the {name} table. Every one of them is in the join lists above.\n\n");
            }

            body.Append(DiagramNotes.For(hood.Drawn.Append(table), graph));

            return body.ToString();
        }
    }
}