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

using Jube.Schema.Relationships.Models;

namespace Jube.Schema.Diagrams
{
    public static class JoinLines
    {
        public const string DeniedPhrase = "not readable by dynamic SQL";

        public static string Render(SchemaRelationship relationship, IReadOnlySet<string> denied)
        {
            var notes = new List<string> { relationship.Label, relationship.CardinalityText };

            if (!relationship.DirectionKnown)
            {
                notes.Add("direction unknown");
            }

            notes.AddRange(new[] { relationship.ChildTable, relationship.ParentTable }
                .Distinct(StringComparer.Ordinal).Where(denied.Contains)
                .Select(table => $"\"{table.Replace("\"", "\"\"", StringComparison.Ordinal)}\" {DeniedPhrase}"));

            return $"{relationship.JoinLine} ({string.Join(", ", notes)})";
        }

        public static string DiagramLabel(SchemaRelationship relationship, IReadOnlySet<string> denied,
            bool columns = true)
        {
            var notes = new List<string> { relationship.Label };

            if (!relationship.DirectionKnown)
            {
                notes.Add("direction unknown");
            }

            if (denied.Contains(relationship.ChildTable) || denied.Contains(relationship.ParentTable))
            {
                notes.Add(DeniedPhrase);
            }

            var origin = string.Join(", ", notes);

            return columns
                ? $"{string.Join(" + ", relationship.ChildColumns)} = {string.Join(" + ", relationship.ParentColumns)}, {origin}"
                : origin;
        }
    }
}