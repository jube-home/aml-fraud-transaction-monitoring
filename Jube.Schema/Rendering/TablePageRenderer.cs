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
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships.Models;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Rendering
{
    public static class TablePageRenderer
    {
        public static GeneratedPage Render(JoinedRelation joined, SchemaArea area,
            IReadOnlyList<RelationDescription> partitions, IReadOnlyList<SchemaRelationship> relationships,
            RelationshipGraph graph)
        {
            var relation = joined.Relation;
            var name = relation.Name;
            var rendered = TableSqlRenderer.Render(relation, partitions);
            var body = new StringBuilder();

            body.Append("\n# ").Append(N(name)).Append("\n\n");

            body.Append(relation.Comment == null
                ? $"The {N(name)} table has no description on its mapped class.\n\n"
                : MarkdownText.Escape(relation.Comment) + "\n\n");

            body.Append($"The {N(name)} table is in the {MarkdownText.Escape(area.Title)} area of the " +
                        $"database schema and has {relation.Columns.Length} columns");

            body.Append(relation.Kind == RelationKind.PartitionedTable
                ? $", partitioned by {MarkdownText.Escape(relation.PartitionKey!)}.\n\n"
                : ".\n\n");

            body.Append(joined.DeniedToDynamicSql
                ? $"Dynamic SQL may not read the {N(name)} table. It is on the protected list that the " +
                  "SQL validator refuses, so no query written by a user or an agent can select from it.\n\n"
                : $"Dynamic SQL may read the {N(name)} table.\n\n");

            body.Append($"## {N(name)} columns\n\n");

            foreach (var block in rendered.ColumnBlocks)
            {
                Block(body, name, block);
            }

            if (rendered.PartitionBlocks.Length > 0)
            {
                body.Append($"## {N(name)} partitions\n\n");

                foreach (var block in rendered.PartitionBlocks)
                {
                    Block(body, name, block);
                }
            }

            body.Append($"## {N(name)} indexes\n\n");

            if (rendered.IndexBlock == null)
            {
                body.Append($"The {N(name)} table has no indexes other than those that enforce its " +
                            "primary key and unique constraints, which are in the table definition above.\n\n");
            }
            else
            {
                Block(body, name, rendered.IndexBlock);
            }

            Relationships(body, name, relationships, graph);

            body.Append($"## {N(name)} code\n\n");

            body.Append(joined.Poco != null
                ? $"The {N(name)} table is mapped by the class `{joined.Poco.Namespace}.{joined.Poco.TypeName}` in `{joined.Poco.SourceFile}`.\n"
                : $"The {N(name)} table has no mapped class in `Jube.Data/Poco`. " +
                  $"{MarkdownText.Escape(joined.NoPocoExplanation ?? string.Empty)}\n");

            var content = FrontMatter.Build(name, area.Title + " Tables", FrontMatter.OverviewTitle, null, false) +
                          MarkdownText.ProtectFromLiquid(body.ToString());

            return new GeneratedPage(PagePath.Table(area.Directory, name), content);
        }

        private static void Block(StringBuilder body, string name, SqlBlock block)
        {
            if (block.Caption.Length > 0)
            {
                body.Append($"{N(name)}: {block.Caption.ToLowerInvariant().TrimEnd('.')}.\n\n");
            }

            body.Append(MarkdownText.Fence("sql", block.Sql)).Append("\n\n");
        }

        private static void Relationships(StringBuilder body, string name,
            IReadOnlyList<SchemaRelationship> relationships,
            RelationshipGraph graph)
        {
            body.Append($"## {N(name)} relationships\n\n");

            var outgoing = relationships.Where(r => r.DirectionKnown && r.ChildTable == name).ToList();
            var incoming = relationships.Where(r => r.DirectionKnown && r.ParentTable == name && r.ChildTable != name)
                .ToList();
            var unknown = relationships.Where(r => !r.DirectionKnown).ToList();

            switch (outgoing.Count)
            {
                case 0 when incoming.Count == 0 && unknown.Count == 0:
                    body.Append($"The {N(name)} table has no declared, mapped or by name relationships.\n\n");
                    break;
                case > 0:
                    body.Append($"The {N(name)} table joins to these tables:\n\n");
                    body.Append(MarkdownText.Fence("text",
                        string.Join("\n", outgoing.Select(r => Line(r, graph.Denied))))).Append("\n\n");
                    break;
            }

            if (incoming.Count > 0)
            {
                body.Append($"These tables join to the {N(name)} table:\n\n");
                body.Append(MarkdownText.Fence("text", string.Join("\n", incoming.Select(r => Line(r, graph.Denied)))))
                    .Append("\n\n");
            }

            if (unknown.Count > 0)
            {
                body.Append(
                    $"The {N(name)} table is also joined to these tables, but the keys do not show which table " +
                    "holds the reference, so no cardinality is stated:\n\n");
                body.Append(MarkdownText.Fence("text", string.Join("\n", unknown.Select(r => Line(r, graph.Denied)))))
                    .Append("\n\n");
            }

            body.Append(TableDiagramRenderer.Render(name, graph));
        }

        public static string N(string name)
        {
            return name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') ? name : MarkdownText.Escape(name);
        }

        public static string Line(SchemaRelationship relationship, IReadOnlySet<string> denied)
        {
            return JoinLines.Render(relationship, denied);
        }
    }
}