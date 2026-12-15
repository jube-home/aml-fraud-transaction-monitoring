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
using Jube.Data.Schema;
using Jube.Schema.Fold.Describers;
using Jube.Schema.Fold.Models;
using LinqToDB.Mapping;

namespace Jube.Schema.Poco
{
    public static class PocoSchemaReader
    {
        private const string DefaultSchema = "public";

        public static SchemaDescription Read(Assembly dataAssembly)
        {
            return Read(dataAssembly, PocoReader.PocoNamespace);
        }

        public static SchemaDescription Read(Assembly dataAssembly, string pocoNamespace)
        {
            var relations = dataAssembly.GetTypes()
                .Where(t => t.Namespace == pocoNamespace && t.IsClass &&
                            t.GetCustomAttribute<TableAttribute>(false) != null)
                .SelectMany(t => Partitions(t).Prepend(Relation(t)))
                .OrderBy(r => r.Schema, StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal)
                .ToImmutableArray();

            return new SchemaDescription(
                [
                    .. dataAssembly.GetCustomAttributes<DatabaseSchemaAttribute>().Select(a => a.Name)
                        .Distinct(StringComparer.Ordinal)
                        .Order(StringComparer.Ordinal)
                ],
                [
                    .. dataAssembly.GetCustomAttributes<DatabaseExtensionAttribute>().Select(a => a.Name)
                        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
                ],
                relations, [], [], []);
        }

        private static RelationDescription Relation(Type type)
        {
            var table = type.GetCustomAttribute<TableAttribute>(false)!;
            var partitioned = type.GetCustomAttribute<TablePartitionedByAttribute>(false);
            var properties = ColumnProperties(type);
            var primaryKey = PrimaryKeyColumns(properties);
            var columns = ColumnOrder(properties).Select(p => Column(p.Property, p.Name, primaryKey.Contains(p.Name)))
                .ToImmutableArray();
            var constraints = ImmutableArray.CreateBuilder<ConstraintDescription>();
            var indexes = ImmutableArray.CreateBuilder<IndexDescription>();

            var primaryKeyName = type.GetCustomAttribute<PrimaryKeyConstraintAttribute>(false);

            if (primaryKeyName != null)
            {
                var constraint = Key(primaryKeyName.Name, ConstraintKind.PrimaryKey, primaryKey,
                    primaryKeyName.Deferrable,
                    primaryKeyName.InitiallyDeferred);

                constraints.Add(constraint);
                indexes.Add(IndexDescriber.Backing(constraint, [.. primaryKeyName.Include]));
            }

            foreach (var unique in type.GetCustomAttributes<UniqueConstraintAttribute>(false))
            {
                var constraint = Key(unique.Name, ConstraintKind.Unique, [.. unique.Columns], unique.Deferrable,
                    unique.InitiallyDeferred);

                constraints.Add(constraint);
                indexes.Add(IndexDescriber.Backing(constraint, [.. unique.Include]));
            }

            foreach (var foreign in type.GetCustomAttributes<ForeignKeyConstraintAttribute>(false))
            {
                constraints.Add(new ConstraintDescription(foreign.Name, ConstraintKind.ForeignKey, [.. foreign.Columns],
                    foreign.ReferencedSchema, foreign.ReferencedTable, [.. foreign.ReferencedColumns],
                    Action(foreign.OnDelete), Action(foreign.OnUpdate), foreign.MatchFull, foreign.Deferrable,
                    foreign.InitiallyDeferred, null, !foreign.NotValid));
            }

            foreach (var check in type.GetCustomAttributes<CheckConstraintAttribute>(false))
            {
                constraints.Add(new ConstraintDescription(check.Name, ConstraintKind.Check,
                    [.. References(check.Expression)], null, null, [], ForeignKeyAction.NoAction,
                    ForeignKeyAction.NoAction, false, check.Deferrable, check.InitiallyDeferred, check.Expression,
                    !check.NotValid));
            }

            foreach (var index in type.GetCustomAttributes<TableIndexAttribute>(false).Where(i => i.Partition == null))
            {
                indexes.Add(Index(index));
            }

            var schema = string.IsNullOrEmpty(table.Schema) ? DefaultSchema : table.Schema;

            return new RelationDescription(schema, PocoReader.TableNameOf(type),
                partitioned == null ? RelationKind.Table : RelationKind.PartitionedTable, columns,
                constraints.ToImmutable(), indexes.ToImmutable(),
                type.GetCustomAttribute<TableCommentAttribute>(false)?.Comment, null, null, null, partitioned?.Key,
                [.. type.GetCustomAttribute<TableStorageAttribute>(false)?.Options ?? []]);
        }

        private static IEnumerable<RelationDescription> Partitions(Type type)
        {
            var table = type.GetCustomAttribute<TableAttribute>(false)!;
            var schema = string.IsNullOrEmpty(table.Schema) ? DefaultSchema : table.Schema;
            var indexes = type.GetCustomAttributes<TableIndexAttribute>(false).Where(i => i.Partition != null).ToList();

            foreach (var partition in type.GetCustomAttributes<TablePartitionAttribute>(false))
            {
                yield return new RelationDescription(schema, partition.Name, RelationKind.Partition, [], [],
                    [.. indexes.Where(i => i.Partition == partition.Name).Select(Index)], partition.Comment, schema,
                    PocoReader.TableNameOf(type), partition.Bound, null, [.. partition.Storage]);
            }
        }

        private static List<(PropertyInfo Property, string Name, int Order, int Declaration)>
            ColumnProperties(Type type)
        {
            var found = new List<(PropertyInfo Property, string Name, int Order, int Declaration)>();
            var declaration = 0;

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                         .OrderBy(p => p.MetadataToken))
            {
                var column = property.GetCustomAttribute<ColumnAttribute>(true);

                if (column is not { IsColumn: true } || property.GetCustomAttribute<NotColumnAttribute>(true) != null ||
                    property.GetCustomAttribute<AssociationAttribute>(true) != null)
                {
                    continue;
                }

                found.Add((property, string.IsNullOrEmpty(column.Name) ? property.Name : column.Name, column.Order,
                    declaration++));
            }

            return found;
        }

        private static IEnumerable<(PropertyInfo Property, string Name)> ColumnOrder(
            List<(PropertyInfo Property, string Name, int Order, int Declaration)> properties)
        {
            return properties.OrderBy(p => p.Order > 0 ? 0 : 1).ThenBy(p => p.Order > 0 ? p.Order : 0)
                .ThenBy(p => p.Declaration).Select(p => (p.Property, p.Name));
        }

        private static ImmutableArray<string> PrimaryKeyColumns(
            List<(PropertyInfo Property, string Name, int Order, int Declaration)> properties)
        {
            var keyed = new List<(string Name, int Order, int Declaration)>();

            foreach (var (property, name, _, declaration) in properties)
            {
                var attribute = property.GetCustomAttribute<PrimaryKeyAttribute>(true);
                var column = property.GetCustomAttribute<ColumnAttribute>(true)!;

                if (attribute != null)
                {
                    keyed.Add((name, attribute.Order, declaration));
                }
                else if (column.IsPrimaryKey)
                {
                    keyed.Add((name, column.PrimaryKeyOrder, declaration));
                }
            }

            return [.. keyed.OrderBy(k => k.Order).ThenBy(k => k.Declaration).Select(k => k.Name)];
        }

        private static ColumnDescription Column(PropertyInfo property, string name, bool primaryKey)
        {
            var identity = property.GetCustomAttribute<ColumnIdentityAttribute>(true);

            return new ColumnDescription(name,
                property.GetCustomAttribute<ColumnTypeAttribute>(true)?.Type ?? string.Empty,
                primaryKey || property.GetCustomAttribute<NotNullAttribute>(true) != null,
                property.GetCustomAttribute<ColumnDefaultAttribute>(true)?.Expression,
                identity == null ? IdentityKind.None
                : identity.Generation == IdentityGeneration.Always ? IdentityKind.Always : IdentityKind.ByDefault,
                property.GetCustomAttribute<ColumnGeneratedAttribute>(true)?.Expression,
                property.GetCustomAttribute<ColumnCommentAttribute>(true)?.Comment);
        }

        private static ConstraintDescription Key(string name, ConstraintKind kind, ImmutableArray<string> columns,
            bool deferrable, bool initiallyDeferred)
        {
            return new ConstraintDescription(name, kind, columns, null, null, [], ForeignKeyAction.NoAction,
                ForeignKeyAction.NoAction, false, deferrable, initiallyDeferred, null, true);
        }

        private static IndexDescription Index(TableIndexAttribute index)
        {
            var keys = index.Keys.Select(PocoIndexKeyText.Parse).ToImmutableArray();
            var references = new List<string>();

            foreach (var key in keys)
            {
                references.AddRange(key.Column != null ? [key.Column] : References(key.Expression!));
            }

            references.AddRange(index.Include);

            if (index.Predicate != null)
            {
                references.AddRange(References(index.Predicate));
            }

            return new IndexDescription(index.Name, index.Unique, index.Method, keys, [.. index.Include],
                index.Predicate,
                [.. references.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)], null,
                index.NullsNotDistinct, index.Comment);
        }

        private static IReadOnlyList<string> References(string expression)
        {
            var parsed = PgSqlParser.Parser.Parse("SELECT " + expression);

            return parsed.Error != null || parsed.Value == null
                ? []
                : ExpressionReferences.Columns(parsed.Value.Stmts[0].Stmt.SelectStmt?.TargetList.FirstOrDefault()
                    ?.ResTarget?.Val);
        }

        private static ForeignKeyAction Action(ReferentialAction action)
        {
            return action switch
            {
                ReferentialAction.Restrict => ForeignKeyAction.Restrict,
                ReferentialAction.Cascade => ForeignKeyAction.Cascade,
                ReferentialAction.SetNull => ForeignKeyAction.SetNull,
                ReferentialAction.SetDefault => ForeignKeyAction.SetDefault,
                _ => ForeignKeyAction.NoAction
            };
        }
    }
}