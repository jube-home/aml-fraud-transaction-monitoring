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
using Jube.Schema.Fold.Models;
using Jube.Schema.Lookup.Models;
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships.Models;
using Jube.Schema.Rendering;

namespace Jube.Schema.Lookup
{
    public static class SchemaLookupText
    {
        public const string DeniedNote =
            "DENIED to dynamic SQL: this table is on the protected list the SQL validator refuses, so no query " +
            "written by a user or an agent can select from it. Do not write SQL against it.";

        public static string NoSuchTable(SchemaTableMatch match)
        {
            var quoted = Quote(match.Asked);

            if (match.Ambiguous)
            {
                return $"Ambiguous table name {quoted}: it matches more than one table when case is ignored, and " +
                       $"names are case sensitive. Ask again with the exact name: {Names(match.Suggestions)}.";
            }

            return match.Suggestions.Length == 0
                ? $"No such table: {quoted}. No table has a similar name. Names are case sensitive, and there is no " +
                  "schema prefix: the tables are the ones in the public schema."
                : $"No such table: {quoted}. Did you mean {Names(match.Suggestions)}? Nothing was guessed: ask again " +
                  "with the exact name.";
        }

        public static string Table(SchemaTableMatch match, IReadOnlyDictionary<string, JoinedRelation> tables,
            Func<string, string?>? access)
        {
            var joined = match.Table!;
            var relation = joined.Relation;
            var builder = new StringBuilder();

            builder.Append("TABLE ").Append(SqlSyntax.Identifier(relation.Name));
            builder.Append(MatchNote(match)).Append('\n');

            builder.Append("kind: ").Append(Kind(relation)).Append('\n');
            builder.Append("area: ").Append(SchemaAreas.For(relation.Name).Title).Append('\n');
            builder.Append("class: ").Append(joined.Poco == null
                ? $"none ({joined.NoPocoExplanation})"
                : $"{joined.Poco.Namespace}.{joined.Poco.TypeName} ({joined.Poco.SourceFile})").Append('\n');

            builder.Append("page: ").Append(PagePath.Table(SchemaAreas.For(relation.Name).Directory, relation.Name))
                .Append('\n');

            builder.Append("dynamic SQL: ").Append(Access(joined, access)).Append('\n');

            if (relation.Comment != null)
            {
                builder.Append("comment: ").Append(OneLine(relation.Comment)).Append('\n');
            }

            if (relation.Kind == RelationKind.Partition)
            {
                builder.Append("partition of: ").Append(SqlSyntax.Identifier(relation.PartitionOf!)).Append(' ')
                    .Append(relation.PartitionBound).Append('\n');

                builder.Append("joins: none of its own; ask for ").Append(SqlSyntax.Identifier(relation.PartitionOf!))
                    .Append(" with SchemaRelations\n");
            }

            if (relation.StorageOptions.Length > 0)
            {
                builder.Append("storage: ").Append(string.Join(", ", relation.StorageOptions)).Append('\n');
            }

            if (relation.PartitionKey != null)
            {
                builder.Append("partitioned by: ").Append(relation.PartitionKey).Append('\n');

                foreach (var partition in tables.Values.Where(t => t.Relation.PartitionOf == relation.Name)
                             .OrderBy(t => t.Relation.Name, StringComparer.Ordinal))
                {
                    builder.Append("  partition ").Append(SqlSyntax.Identifier(partition.Relation.Name)).Append(' ')
                        .Append(partition.Relation.PartitionBound).Append('\n');
                }
            }

            builder.Append("columns (").Append(relation.Columns.Length).Append("), in table order:\n");

            var position = 0;

            foreach (var column in relation.Columns)
            {
                position++;

                builder.Append("  ").Append(position).Append(". ")
                    .Append(ColumnSqlRenderer.Definition(relation, column));

                if (column.Comment != null)
                {
                    builder.Append(" -- ").Append(OneLine(column.Comment));
                }

                builder.Append('\n');
            }

            Constraints(builder, relation, ConstraintKind.PrimaryKey, "primary key");
            Constraints(builder, relation, ConstraintKind.Unique, "unique constraints");
            Constraints(builder, relation, ConstraintKind.ForeignKey, "foreign keys declared by the database");
            Constraints(builder, relation, ConstraintKind.Check, "check constraints");

            var indexes = relation.Indexes.Where(i => i.BackingConstraint == null)
                .OrderBy(i => i.Name, StringComparer.Ordinal).ToList();

            if (indexes.Count > 0)
            {
                builder.Append("indexes (").Append(indexes.Count).Append(", besides those behind the constraints):\n");

                foreach (var index in indexes)
                {
                    builder.Append("  ").Append(IndexSqlRenderer.Statement(relation, index)).Append('\n');
                }
            }

            if (relation.Kind != RelationKind.Partition)
            {
                builder.Append(
                    "joins: every join of this table, declared, mapped in code and by name, is returned by " +
                    "SchemaRelations; a chain of joins to another table by SchemaJoinPath\n");
            }

            return builder.ToString().TrimEnd('\n');
        }

        public static string Relations(SchemaTableMatch match, IReadOnlyList<SchemaRelationship> relationships,
            IReadOnlySet<string> denied, Func<string, string?>? access)
        {
            var joined = match.Table!;
            var name = joined.Relation.Name;
            var builder = new StringBuilder();

            builder.Append("JOINS of ").Append(SqlSyntax.Identifier(name)).Append(MatchNote(match)).Append(": ")
                .Append(relationships.Count).Append(" in all (")
                .Append(relationships.Count(r => r.Origin == RelationshipOrigin.Declared)).Append(" declared, ")
                .Append(relationships.Count(r => r.Origin == RelationshipOrigin.MappedInCode))
                .Append(" mapped in code, ")
                .Append(relationships.Count(r => r.Origin == RelationshipOrigin.ByName)).Append(" by name)\n");

            builder.Append("dynamic SQL: ").Append(Access(joined, access)).Append('\n');

            if (joined.Relation.Kind == RelationKind.Partition)
            {
                builder.Append("This table is a partition of ")
                    .Append(SqlSyntax.Identifier(joined.Relation.PartitionOf!))
                    .Append(" and has no joins of its own; ask for ")
                    .Append(SqlSyntax.Identifier(joined.Relation.PartitionOf!))
                    .Append(".\n");

                return builder.ToString().TrimEnd('\n');
            }

            if (relationships.Count == 0)
            {
                builder.Append(
                    "No join of any kind is declared, mapped in code or inferable by name for this table.\n");

                return builder.ToString().TrimEnd('\n');
            }

            builder.Append(
                "Each line is a ready join condition; the label says how the join is known: declared (a foreign " +
                "key the database holds), mapped in code (an association on the class) or by name (an integer " +
                "column named for the table). The table on the left of = holds the key, the table on the right " +
                "is the one it points to.\n");

            foreach (var relationship in relationships)
            {
                builder.Append(JoinLines.Render(relationship, denied)).Append('\n');
            }

            return builder.ToString().TrimEnd('\n');
        }

        public static string JoinPath(SchemaJoinPathResult result, IReadOnlySet<string> denied,
            Func<string, string?>? access)
        {
            switch (result.Outcome)
            {
                case SchemaJoinPathOutcome.UnknownTable:
                {
                    var lines = new List<string>();

                    if (result.From.Table == null)
                    {
                        lines.Add("from: " + NoSuchTable(result.From));
                    }

                    if (result.To.Table == null)
                    {
                        lines.Add("to: " + NoSuchTable(result.To));
                    }

                    return string.Join("\n", lines);
                }
                case SchemaJoinPathOutcome.SameTable:
                    return
                        $"JOIN PATH {SqlSyntax.Identifier(result.From.Table!.Relation.Name)} to itself: no join is needed; " +
                        "the path has 0 steps. A join of the table to itself, if it has one, is among its lines " +
                        "from SchemaRelations.";
                case SchemaJoinPathOutcome.NoPath:
                    return $"JOIN PATH {SqlSyntax.Identifier(result.From.Table!.Relation.Name)} to " +
                           $"{SqlSyntax.Identifier(result.To.Table!.Relation.Name)}: no path. There is no chain of " +
                           $"{SchemaJoinPathFinder.MaximumSteps} joins or fewer, of any kind, between them. Do not invent " +
                           "a join: ask SchemaRelations for each table and look for a table that both reach.";
                case SchemaJoinPathOutcome.Found:
                default:
                    break;
            }

            var builder = new StringBuilder();
            var from = result.From.Table!.Relation.Name;
            var to = result.To.Table!.Relation.Name;

            builder.Append("JOIN PATH ").Append(SqlSyntax.Identifier(from)).Append(" to ")
                .Append(SqlSyntax.Identifier(to))
                .Append(": ").Append(result.Steps.Length).Append(result.Steps.Length == 1 ? " step" : " steps")
                .Append(
                    " (the shortest; where lengths tie, declared joins are preferred to mapped in code to by name)\n");

            List<string> chain = [from, .. result.Steps.Select(s => s.ToTable)];

            builder.Append("chain: ").Append(string.Join(" -> ", chain.Select(SqlSyntax.Identifier))).Append('\n');

            var number = 0;

            foreach (var step in result.Steps)
            {
                number++;

                builder.Append(number).Append(". ").Append(JoinLines.Render(step.Join, denied)).Append('\n');

                if (step.OtherJoinsBetweenTheSameTables.Length <= 0)
                {
                    continue;
                }

                foreach (var other in step.OtherJoinsBetweenTheSameTables)
                {
                    builder.Append("   also joins these two: ").Append(JoinLines.Render(other, denied)).Append('\n');
                }
            }

            var through = chain.Where(denied.Contains).ToList();

            if (through.Count > 0)
            {
                builder.Append("WARNING: the path passes through ")
                    .Append(string.Join(", ", through.Select(SqlSyntax.Identifier)))
                    .Append(
                        ", which dynamic SQL may not read; a query along this path cannot be run with RunSqlQuery.\n");
            }

            if (result.AlternativeCount <= 0)
            {
                return builder.ToString().TrimEnd('\n');
            }

            builder.Append("alternatives: ").Append(result.AlternativeCount)
                .Append(result.AlternativeCount == 1
                    ? " other chain of the same length exists"
                    : " other chains of the same length exist");

            if (result.AlternativeChains.Length > 0)
            {
                builder.Append(", for example ").Append(string.Join("; ",
                    result.AlternativeChains.Select(c => string.Join(" -> ", c.Select(SqlSyntax.Identifier)))));
            }

            builder.Append('\n');

            return builder.ToString().TrimEnd('\n');
        }

        private static void Constraints(StringBuilder builder, RelationDescription relation, ConstraintKind kind,
            string title)
        {
            var constraints = relation.Constraints.Where(c => c.Kind == kind)
                .OrderBy(c => c.Name, StringComparer.Ordinal).ToList();

            if (constraints.Count == 0)
            {
                return;
            }

            builder.Append(title).Append(" (").Append(constraints.Count).Append("):\n");

            foreach (var constraint in constraints)
            {
                builder.Append("  ").Append(ConstraintSqlRenderer.Definition(relation, constraint)).Append('\n');
            }
        }

        private static string Access(JoinedRelation joined, Func<string, string?>? access)
        {
            if (joined.DeniedToDynamicSql)
            {
                return DeniedNote;
            }

            var note = access?.Invoke(joined.Relation.Name);

            return note ?? "not on the protected list";
        }

        private static string Kind(RelationDescription relation)
        {
            return relation.Kind switch
            {
                RelationKind.PartitionedTable => "partitioned table",
                RelationKind.Partition => "partition",
                _ => "table"
            };
        }

        private static string MatchNote(SchemaTableMatch match)
        {
            return match.MatchedIgnoringCase
                ? $" (matched {Quote(match.Asked)} ignoring case; use this exact name)"
                : string.Empty;
        }

        private static string Names(IEnumerable<string> names)
        {
            return string.Join(", ", names.Select(SqlSyntax.Identifier));
        }

        private static string Quote(string text)
        {
            return $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        private static string OneLine(string text)
        {
            return text.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ').Replace('\r', ' ');
        }
    }
}