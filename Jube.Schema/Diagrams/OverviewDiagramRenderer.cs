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
using Jube.Schema.Relationships.Models;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Diagrams
{
    public static class OverviewDiagramRenderer
    {
        public static string Render(IReadOnlyList<(SchemaArea Area, IReadOnlyList<string> Tables)> areas,
            IReadOnlyList<SchemaRelationship> relationships)
        {
            var areaOf = areas.SelectMany(a => a.Tables.Select(t => (Table: t, a.Area)))
                .ToDictionary(x => x.Table, x => x.Area, StringComparer.Ordinal);

            var crossing = relationships
                .Where(r => areaOf.ContainsKey(r.ChildTable) && areaOf.ContainsKey(r.ParentTable) &&
                            areaOf[r.ChildTable] != areaOf[r.ParentTable])
                .GroupBy(r => (Child: areaOf[r.ChildTable], Parent: areaOf[r.ParentTable]))
                .OrderBy(g => g.Key.Child.Title, StringComparer.Ordinal).ThenBy(g => g.Key.Parent.Title, StringComparer.Ordinal)
                .ToList();

            var entities = areas.Select(a =>
            {
                var id = MermaidIdentifiers.Entity(a.Area.Directory);

                return new ErdEntity(id, a.Area.Title == id ? null : a.Area.Title, []);
            }).ToList();

            var links = crossing.Select(g => new ErdLink(
                MermaidIdentifiers.Entity(g.Key.Child.Directory), "}o", "..", "o{",
                MermaidIdentifiers.Entity(g.Key.Parent.Directory),
                $"{MarkdownText.Plural(g.Count(), "join")} from child tables to parent tables")).ToList();

            var body = new StringBuilder();

            body.Append("The diagram of the database schema shows each area as one entity and each pair of areas that " +
                        "are joined as one line, labelled with the number of joins and drawn from the area that holds " +
                        "the child tables to the area that holds the parent tables. The lines state no cardinality because " +
                        "an area holds many tables. The counts are the same as in the list of joins between areas above.\n\n");

            body.Append(MermaidWriter.Write(new ErdDiagram([.. entities], [.. links]))).Append("\n\n");

            var renamed = areas.Where(a => MermaidIdentifiers.Entity(a.Area.Directory) != a.Area.Title).ToList();

            body.Append("Entity names in the diagram are the area folder names, shown with the area title: ");
            body.Append(string.Join(", ", renamed.Select(a => $"{TablePageRenderer.N(MermaidIdentifiers.Entity(a.Area.Directory))} is " +
                                                              $"the {MarkdownText.Escape(a.Area.Title)} area")));
            body.Append(".\n");

            return body.ToString();
        }
    }
}
