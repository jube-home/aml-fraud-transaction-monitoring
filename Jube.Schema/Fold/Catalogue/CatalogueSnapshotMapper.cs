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

using Jube.Data.Query.GetPostgresSchemaDescriptionQuery;
using Jube.Data.Query.GetPostgresSchemaDescriptionQuery.Models;
using Jube.Schema.Fold.Catalogue.Models;

namespace Jube.Schema.Fold.Catalogue
{
    public static class CatalogueSnapshotMapper
    {
        private const string LogicalSchema = "public";

        public static CatalogueSnapshot Map(PostgresSchemaDescriptionRows rows)
        {
            var application = rows.ApplicationSchema;

            return new CatalogueSnapshot(
                [.. rows.Schemas.Where(s => s == LogicalSchema || s != application)],
                [.. rows.Extensions],
                [
                    .. rows.Relations.Select(r => new CatalogueRelationRow(Logical(r.SchemaName, application),
                        r.RelationName, r.RelationKind[0],
                        r.ParentSchemaName == null ? null : Logical(r.ParentSchemaName, application),
                        r.ParentRelationName, r.PartitionBound, r.PartitionKey,
                        string.IsNullOrEmpty(r.StorageOptions)
                            ? []
                            : r.StorageOptions.Split(GetPostgresSchemaDescriptionQuery.StorageOptionSeparator),
                        r.Comment))
                ],
                [
                    .. rows.Columns.Select(c => new CatalogueColumnRow(Logical(c.SchemaName, application),
                        c.RelationName, c.Position, c.ColumnName, c.TypeName, c.NotNull, c.DefaultExpression,
                        Single(c.Identity), Single(c.Generated), c.Comment))
                ],
                [
                    .. rows.Constraints.Select(c => new CatalogueConstraintRow(Logical(c.SchemaName, application),
                        c.RelationName, c.ConstraintName, c.Definition))
                ],
                [
                    .. rows.Indexes.Select(i => new CatalogueIndexRow(Logical(i.SchemaName, application),
                        i.RelationName, i.IndexName, LogicalIndex(i.Definition, application), i.Valid, i.Comment))
                ]);
        }

        private static string Logical(string schema, string application)
        {
            return schema == application ? LogicalSchema : schema;
        }

        private static string LogicalIndex(string definition, string application)
        {
            if (application == LogicalSchema)
            {
                return definition;
            }

            var parsed = PgSqlParser.Parser.Parse(definition);
            var relation = parsed.Value?.Stmts.FirstOrDefault()?.Stmt.IndexStmt?.Relation;

            if (relation == null || relation.Schemaname != application)
            {
                return definition;
            }

            relation.Schemaname = LogicalSchema;

            var deparsed = PgSqlParser.Parser.Deparse(parsed.Value!);

            return deparsed.Error == null ? deparsed.Value! : definition;
        }

        private static char Single(string value)
        {
            return value.Length == 0 ? '\0' : value[0];
        }
    }
}