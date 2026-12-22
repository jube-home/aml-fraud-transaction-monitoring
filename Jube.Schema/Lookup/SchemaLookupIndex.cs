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
using System.Reflection;
using Jube.Schema.Constitution;
using Jube.Schema.Lookup.Models;
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships;
using Jube.Schema.Relationships.Models;

namespace Jube.Schema.Lookup
{
    public sealed class SchemaLookupIndex
    {
        private readonly IReadOnlyDictionary<string, JoinedRelation> tables;
        private readonly Dictionary<string, ImmutableArray<SchemaRelationship>> relationshipsByTable;
        private readonly SchemaJoinPathFinder finder;

        public SchemaLookupIndex(JoinedSchema joined, ImmutableArray<SchemaRelationship> relationships)
        {
            tables = joined.Relations.Where(r => r.Relation.Schema == "public")
                .ToDictionary(r => r.Relation.Name, r => r, StringComparer.Ordinal);

            Relationships = relationships;
            Denied = tables.Values.Where(t => t.DeniedToDynamicSql).Select(t => t.Relation.Name)
                .ToHashSet(StringComparer.Ordinal);

            var byTable = new Dictionary<string, List<SchemaRelationship>>(StringComparer.Ordinal);

            foreach (var relationship in relationships)
            {
                Add(byTable, relationship.ChildTable, relationship);

                if (!string.Equals(relationship.ChildTable, relationship.ParentTable, StringComparison.Ordinal))
                {
                    Add(byTable, relationship.ParentTable, relationship);
                }
            }

            relationshipsByTable = byTable.ToDictionary(
                t => t.Key,
                t => t.Value.OrderBy(r => (int)r.Origin)
                    .ThenBy(r => OtherTable(r, t.Key), StringComparer.Ordinal)
                    .ThenBy(r => r.JoinLine, StringComparer.Ordinal)
                    .ToImmutableArray(),
                StringComparer.Ordinal);

            finder = new SchemaJoinPathFinder(relationships);
        }

        public ImmutableArray<SchemaRelationship> Relationships { get; }

        public IReadOnlySet<string> Denied { get; }

        public IEnumerable<string> TableNames => tables.Keys.Order(StringComparer.Ordinal);

        public IReadOnlyCollection<JoinedRelation> Tables => [.. tables.Values];

        public static SchemaLookupIndex Build(Assembly data)
        {
            var joined = SchemaConstitution.Join(data);

            return new SchemaLookupIndex(joined, RelationshipCatalogue.Build(joined));
        }

        public SchemaTableMatch Find(string? name)
        {
            return SchemaNameMatcher.Match(name, tables);
        }

        public ImmutableArray<SchemaRelationship> RelationshipsOf(string table)
        {
            return relationshipsByTable.TryGetValue(table, out var found) ? found : [];
        }

        public SchemaJoinPathResult JoinPath(string? from, string? to)
        {
            var source = Find(from);
            var target = Find(to);

            if (source.Table == null || target.Table == null)
            {
                return new SchemaJoinPathResult(SchemaJoinPathOutcome.UnknownTable, source, target, [], [], 0,
                    SchemaJoinPathFinder.MaximumSteps);
            }

            var sourceName = source.Table.Relation.Name;
            var targetName = target.Table.Relation.Name;

            if (string.Equals(sourceName, targetName, StringComparison.Ordinal))
            {
                return new SchemaJoinPathResult(SchemaJoinPathOutcome.SameTable, source, target, [], [], 0,
                    SchemaJoinPathFinder.MaximumSteps);
            }

            var found = finder.Find(sourceName, targetName);

            return found == null
                ? new SchemaJoinPathResult(SchemaJoinPathOutcome.NoPath, source, target, [], [], 0,
                    SchemaJoinPathFinder.MaximumSteps)
                : new SchemaJoinPathResult(SchemaJoinPathOutcome.Found, source, target, found.Value.Steps,
                    found.Value.Alternatives, found.Value.AlternativeCount, SchemaJoinPathFinder.MaximumSteps);
        }

        public string Table(string? name, Func<string, string?>? access = null)
        {
            var match = Find(name);

            return match.Table == null
                ? SchemaLookupText.NoSuchTable(match)
                : SchemaLookupText.Table(match, tables, access);
        }

        public string Relations(string? name, Func<string, string?>? access = null)
        {
            var match = Find(name);

            return match.Table == null
                ? SchemaLookupText.NoSuchTable(match)
                : SchemaLookupText.Relations(match, RelationshipsOf(match.Table.Relation.Name), Denied, access);
        }

        public string JoinPathText(string? from, string? to, Func<string, string?>? access = null)
        {
            return SchemaLookupText.JoinPath(JoinPath(from, to), Denied, access);
        }

        public static string OtherTable(SchemaRelationship relationship, string table)
        {
            return string.Equals(relationship.ChildTable, table, StringComparison.Ordinal)
                ? relationship.ParentTable
                : relationship.ChildTable;
        }

        private static void Add(Dictionary<string, List<SchemaRelationship>> byTable, string table,
            SchemaRelationship relationship)
        {
            if (!byTable.TryGetValue(table, out var list))
            {
                byTable[table] = list = [];
            }

            list.Add(relationship);
        }
    }
}