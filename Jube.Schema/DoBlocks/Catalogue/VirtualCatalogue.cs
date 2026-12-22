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

using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Interfaces;
using Jube.Schema.DoBlocks.Values;
using Jube.Schema.Fold.Models;

namespace Jube.Schema.DoBlocks.Catalogue
{
    internal sealed class VirtualCatalogue(ICatalogueView view)
    {
        public const long PgClassOid = 1259;

        private const long PgCatalogNamespace = 11;
        private const long PublicNamespace = 2200;
        private const long FirstRelation = 16384;
        private const long FirstIndex = 1_000_000;

        private readonly Dictionary<string, VirtualTable> tables = new(StringComparer.Ordinal);
        private Model? model;

        public VirtualTable Table(string? schema, string name)
        {
            var key = (schema ?? "pg_catalog") + "." + name;

            if (tables.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var built = Build(schema, name);

            tables[key] = built;

            return built;
        }

        public PlRegclass? Resolve(string? schema, string name)
        {
            if (name == "pg_class" && schema is null or "pg_catalog")
            {
                return new PlRegclass(PgClassOid, "pg_catalog", "pg_class");
            }

            var current = Current();
            var target = schema ?? "public";

            return current.Classes
                .Where(entry => entry.Schema == target && entry.Name == name)
                .Select(entry => new PlRegclass(entry.Oid, entry.Schema, entry.Name))
                .FirstOrDefault();
        }

        private VirtualTable Build(string? schema, string name)
        {
            var current = Current();

            return (schema, name) switch
            {
                (null or "pg_catalog", "pg_namespace") => new VirtualTable(name, ["oid", "nspname"],
                    [.. current.Namespaces.Select(n => new object?[] { n.Oid, n.Name })]),
                (null or "pg_catalog", "pg_class") => new VirtualTable(name,
                    ["oid", "relname", "relnamespace", "relkind", "reltuples"],
                    [.. current.Classes.Select(c => new object?[] { c.Oid, c.Name, c.NamespaceOid, c.Kind, 0L })]),
                (null or "pg_catalog", "pg_attribute") => new VirtualTable(name,
                    ["attrelid", "attname", "attnum", "attisdropped"],
                    [.. current.Attributes.Select(a => new object?[] { a.Oid, a.Name, (long)a.Number, false })]),
                (null or "pg_catalog", "pg_constraint") => new VirtualTable(name,
                    ["conname", "conrelid", "contype"],
                    [.. current.Constraints.Select(c => new object?[] { c.Name, c.RelationOid, c.Type })]),
                (null or "pg_catalog", "pg_index") => new VirtualTable(name,
                    ["indexrelid", "indrelid", "indisunique"],
                    [.. current.Indexes.Select(i => new object?[] { i.Oid, i.RelationOid, i.Unique })]),
                (null or "pg_catalog", "pg_indexes") => new VirtualTable(name,
                    ["schemaname", "tablename", "indexname", "indexdef"],
                    [.. current.Indexes.Select(i => new object?[] { i.Schema, i.Table, i.Name, i.Definition })]),
                (null or "pg_catalog", "pg_sequences") => new VirtualTable(name, ["schemaname", "sequencename"], []),
                (null or "pg_catalog", "pg_depend") => new VirtualTable(name,
                    ["classid", "objid", "objsubid", "refobjid", "deptype"], []),
                (null or "pg_catalog", "pg_description") => new VirtualTable(name,
                    ["objoid", "classoid", "objsubid", "description"],
                    [.. current.Descriptions.Select(d => new object?[] { d.Oid, PgClassOid, (long)d.SubId, d.Text })]),
                ("information_schema", "tables") => new VirtualTable(name,
                    ["table_schema", "table_name", "table_type"],
                    [
                        .. current.Classes.Where(c => c.Kind is "r" or "p")
                            .Select(c => new object?[] { c.Schema, c.Name, "BASE TABLE" })
                    ]),
                ("information_schema", "columns") => new VirtualTable(name,
                    ["table_schema", "table_name", "column_name", "ordinal_position", "is_nullable"],
                    [
                        .. current.Columns.Select(c => new object?[]
                            { c.Schema, c.Table, c.Name, (long)c.Number, c.NotNull ? "NO" : "YES" })
                    ]),
                _ => throw new NotEvaluableException(
                    $"The catalogue relation {(schema == null ? string.Empty : schema + ".")}{name} is not part of the model")
            };
        }

        private Model Current()
        {
            return model ??= Model.Create(view.Relations);
        }

        private sealed record NamespaceRow(long Oid, string Name);

        private sealed record ClassRow(long Oid, string Schema, string Name, long NamespaceOid, string Kind);

        private sealed record AttributeRow(long Oid, string Name, int Number);

        private sealed record ConstraintRow(string Name, long RelationOid, string Type);

        private sealed record IndexRow(
            long Oid,
            long RelationOid,
            string Schema,
            string Table,
            string Name,
            bool Unique,
            string Definition);

        private sealed record DescriptionRow(long Oid, int SubId, string Text);

        private sealed record ColumnRow(string Schema, string Table, string Name, int Number, bool NotNull);

        private sealed class Model
        {
            public List<NamespaceRow> Namespaces { get; } = [];

            public List<ClassRow> Classes { get; } = [];

            public List<AttributeRow> Attributes { get; } = [];

            public List<ConstraintRow> Constraints { get; } = [];

            public List<IndexRow> Indexes { get; } = [];

            public List<DescriptionRow> Descriptions { get; } = [];

            public List<ColumnRow> Columns { get; } = [];

            private static string ExpressionName(int sequence)
            {
                return sequence == 0 ? "expr" : "expr" + sequence;
            }

            public static Model Create(IReadOnlyList<RelationDescription> relations)
            {
                var model = new Model();
                var ordered = relations.OrderBy(r => r.Schema, StringComparer.Ordinal)
                    .ThenBy(r => r.Name, StringComparer.Ordinal).ToList();

                var schemas = ordered.Select(r => r.Schema).Append("public").Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal).ToList();

                var namespaceOids = new Dictionary<string, long> { ["pg_catalog"] = PgCatalogNamespace };

                model.Namespaces.Add(new NamespaceRow(PgCatalogNamespace, "pg_catalog"));

                var counter = 0;

                foreach (var schema in schemas)
                {
                    var oid = schema == "public" ? PublicNamespace : 20000 + counter++;

                    namespaceOids[schema] = oid;
                    model.Namespaces.Add(new NamespaceRow(oid, schema));
                }

                var relationOid = FirstRelation;
                var indexOid = FirstIndex;

                foreach (var relation in ordered)
                {
                    var oid = relationOid++;
                    var kind = relation.Kind == RelationKind.PartitionedTable ? "p" : "r";

                    model.Classes.Add(new ClassRow(oid, relation.Schema, relation.Name,
                        namespaceOids[relation.Schema], kind));

                    if (relation.Comment != null)
                    {
                        model.Descriptions.Add(new DescriptionRow(oid, 0, relation.Comment));
                    }

                    for (var i = 0; i < relation.Columns.Length; i++)
                    {
                        var column = relation.Columns[i];

                        model.Attributes.Add(new AttributeRow(oid, column.Name, i + 1));
                        model.Columns.Add(new ColumnRow(relation.Schema, relation.Name, column.Name, i + 1,
                            column.NotNull));

                        if (column.Comment != null)
                        {
                            model.Descriptions.Add(new DescriptionRow(oid, i + 1, column.Comment));
                        }
                    }

                    foreach (var constraint in relation.Constraints)
                    {
                        model.Constraints.Add(new ConstraintRow(constraint.Name, oid, constraint.Kind switch
                        {
                            ConstraintKind.PrimaryKey => "p",
                            ConstraintKind.Unique => "u",
                            ConstraintKind.ForeignKey => "f",
                            _ => "c"
                        }));
                    }

                    foreach (var index in relation.Indexes.OrderBy(i => i.Name, StringComparer.Ordinal))
                    {
                        var currentIndexOid = indexOid++;

                        model.Classes.Add(new ClassRow(currentIndexOid, relation.Schema, index.Name,
                            namespaceOids[relation.Schema], "i"));

                        model.Indexes.Add(new IndexRow(currentIndexOid, oid, relation.Schema, relation.Name,
                            index.Name, index.Unique, IndexDefinitionRenderer.Render(relation, index)));

                        var expressions = 0;
                        var number = 1;

                        foreach (var name in index.Keys.Select(key => key.Column ?? ExpressionName(expressions++)))
                        {
                            model.Attributes.Add(new AttributeRow(currentIndexOid, name, number++));
                        }

                        foreach (var include in index.Include)
                        {
                            model.Attributes.Add(new AttributeRow(currentIndexOid, include, number++));
                        }

                        if (index.Comment != null)
                        {
                            model.Descriptions.Add(new DescriptionRow(currentIndexOid, 0, index.Comment));
                        }
                    }
                }

                return model;
            }
        }
    }
}