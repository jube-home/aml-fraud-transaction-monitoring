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

using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;
using Jube.Schema.Fold.Serialisation;
using Jube.Schema.Poco.Models;
using Jube.Schema.Reading;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Constitution
{
    public static class SchemaRoundTrip
    {
        public static SchemaDescription Fold(IEnumerable<GeneratedPage> pages)
        {
            var fold = new SchemaFold();

            fold.Apply(SchemaPageReader.Statements(pages), CancellationToken.None);

            return fold.Describe();
        }

        public static string Expected(JoinedSchema joined)
        {
            var rendered = joined.Relations.Where(r => r.Relation.Kind == RelationKind.Partition ||
                                                       SchemaPageBuilder.IsRendered(r))
                .Select(r => r.Relation).OrderBy(r => r.Schema, StringComparer.Ordinal)
                .ThenBy(r => r.Name, StringComparer.Ordinal).ToList();

            return Serialise(joined.Description.Schemas, joined.Description.Extensions, rendered);
        }

        public static string Actual(SchemaDescription description)
        {
            return Serialise(description.Schemas, description.Extensions,
            [
                .. description.Relations.OrderBy(r => r.Schema, StringComparer.Ordinal)
                    .ThenBy(r => r.Name, StringComparer.Ordinal)
            ]);
        }

        private static string Serialise(IEnumerable<string> schemas, IEnumerable<string> extensions,
            IReadOnlyList<RelationDescription> relations)
        {
            return CanonicalSchemaSerialiser.SerialiseRelations(new SchemaDescription([.. schemas], [.. extensions],
                [.. relations.Select(Canonical)], [], [], []));
        }

        private static RelationDescription Canonical(RelationDescription relation)
        {
            return relation with
            {
                Constraints =
                [
                    .. relation.Constraints.OrderBy(c => c.Kind).ThenBy(c => c.Name, StringComparer.Ordinal)
                ],
                Indexes = [.. relation.Indexes.OrderBy(i => i.Name, StringComparer.Ordinal)]
            };
        }
    }
}