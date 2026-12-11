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
using Jube.Schema.Rendering;

namespace Jube.Schema.Diagrams
{
    public static class DiagramNotes
    {
        public const string LineStyles = "A solid line is a foreign key that the database declares and a dotted line is " +
                                         "a join that it does not declare. Each line is labelled with the columns joined " +
                                         "and where the join comes from.";

        public static string For(IEnumerable<string> tables, RelationshipGraph graph)
        {
            var distinct = tables.Distinct(StringComparer.Ordinal).OrderBy(t => t, StringComparer.Ordinal).ToList();
            var renamed = distinct.Where(t => !graph.Names.IsSameAsTable(t)).ToList();
            var denied = distinct.Where(graph.Denied.Contains).ToList();
            var builder = new StringBuilder();

            if (renamed.Count == 0)
            {
                builder.Append("Every entity in the diagram is named exactly as its table.\n\n");
            }
            else
            {
                builder.Append("Entity names in the diagram are plain identifiers, so these entities stand for tables " +
                               "whose names are not:\n\n");

                builder.Append(MarkdownText.Fence("text",
                    string.Join("\n", renamed.Select(t => $"{graph.Names.Id(t)} = {SqlSyntax.Identifier(t)}"))));

                builder.Append("\n\nEvery other entity is named exactly as its table.\n\n");
            }

            if (denied.Count > 0)
            {
                builder.Append($"Not readable by dynamic SQL: " +
                               $"{string.Join(", ", denied.Select(SqlSyntax.Identifier))}. " +
                               "These tables are shown so the schema is complete, but a query written by a user or an " +
                               "agent cannot select from them.\n\n");
            }

            return builder.ToString();
        }
    }
}
