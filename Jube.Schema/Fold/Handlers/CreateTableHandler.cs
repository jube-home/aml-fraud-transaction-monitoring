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
using Jube.Schema.Fold.Describers;
using Jube.Schema.Fold.Models;
using PgSqlParser;

namespace Jube.Schema.Fold.Handlers
{
    internal static class CreateTableHandler
    {
        public static FoldOutcome Apply(FoldState state, FoldContext context, CreateStmt create)
        {
            var (declaredSchema, name) = QualifiedNames.FromRangeVar(create.Relation);

            if (create.Relation.Relpersistence == "t" || QualifiedNames.IsTemporarySchema(declaredSchema))
            {
                state.AddTemporary(name);
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

                return FoldOutcome.NoSchemaEffect;
            }

            var schema = QualifiedNames.Resolve(declaredSchema);

            if (state.Find(schema, name) != null)
            {
                if (!create.IfNotExists)
                {
                    return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists, $"{schema}.{name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            var unsupported = Unsupported(create);

            if (unsupported != null)
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedConstruct, unsupported);
            }

            if (create.Partbound != null)
            {
                return Partition(state, context, create, schema, name);
            }

            var columns = ImmutableArray.CreateBuilder<ColumnDescription>();
            var constraints = new List<(Constraint Constraint, IReadOnlyList<string> Context)>();

            foreach (var element in create.TableElts)
            {
                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (element.NodeCase)
                {
                    case Node.NodeOneofCase.ColumnDef:
                        var (column, inline) = ColumnDescriber.Describe(element.ColumnDef, name);

                        if (columns.Any(c => c.Name == column.Name))
                        {
                            return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists,
                                $"column {name}.{column.Name}");
                        }

                        columns.Add(column);
                        constraints.AddRange(inline.Select(i => (i, (IReadOnlyList<string>)[column.Name])));

                        break;
                    case Node.NodeOneofCase.Constraint:
                        constraints.Add((element.Constraint, []));

                        break;
                    default:
                        return state.Unhandled(context, UnhandledKind.UnsupportedConstruct,
                            "table element " + element.NodeCase);
                }
            }

            var relation = new RelationDescription(schema, name,
                create.Partspec != null ? RelationKind.PartitionedTable : RelationKind.Table, columns.ToImmutable(),
                [], [], null, null, null, null, create.Partspec != null ? PartitionKey(create.Partspec) : null,
                StorageOptions(create));

            foreach (var (constraint, contextColumns) in constraints
                         .OrderBy(c => c.Constraint.Contype == ConstrType.ConstrPrimary ? 0 : 1))
            {
                var (updated, failure) = ConstraintApplier.Add(state, context, relation, constraint, contextColumns);

                if (failure != null)
                {
                    return failure.Value;
                }

                relation = updated;
            }

            state.Put(relation);

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Partition(FoldState state, FoldContext context, CreateStmt create, string schema,
            string name)
        {
            if (create.InhRelations.Count != 1 || create.TableElts.Count > 0)
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedConstruct,
                    "partition with its own elements or more than one parent");
            }

            var (parentSchema, parent) = QualifiedNames.FromRangeVar(create.InhRelations[0].RangeVar);

            state.Put(new RelationDescription(schema, name, RelationKind.Partition, [], [], [], null,
                QualifiedNames.Resolve(parentSchema), parent, Bound(create), null, StorageOptions(create)));

            return FoldOutcome.Applied;
        }

        private static string? Unsupported(CreateStmt create)
        {
            if (create.Partbound == null && create.InhRelations.Count > 0)
            {
                return "INHERITS";
            }

            if (create.OfTypename != null)
            {
                return "typed table";
            }

            if (create.Tablespacename != string.Empty || create.AccessMethod != string.Empty)
            {
                return "tablespace or access method";
            }

            return create.Constraints.Count > 0 ? "legacy constraints list" : null;
        }

        private static ImmutableArray<string> StorageOptions(CreateStmt create)
        {
            return [.. create.Options.Select(o => o.DefElem).Select(Option)];
        }

        private static string Option(DefElem option)
        {
            var value = option.Arg?.NodeCase switch
            {
                Node.NodeOneofCase.Integer => option.Arg.Integer.Ival.ToString(),
                Node.NodeOneofCase.Float => option.Arg.Float.Fval,
                Node.NodeOneofCase.String => option.Arg.String.Sval,
                Node.NodeOneofCase.Boolean => option.Arg.Boolean.Boolval ? "true" : "false",
                null => "true",
                _ => option.Arg.NodeCase.ToString()
            };

            return $"{option.Defname}={value}";
        }

        private static string Bound(CreateStmt create)
        {
            var bound = create.Clone();

            bound.Options.Clear();

            var text = PgSqlParser.Parser.Deparse(new ParseResult
            {
                Version = 170000,
                Stmts = { new RawStmt { Stmt = new Node { CreateStmt = bound } } }
            }).Value ?? string.Empty;

            var marker = text.IndexOf(" FOR VALUES", StringComparison.Ordinal);

            if (marker >= 0)
            {
                return text[(marker + 1)..];
            }

            var fallback = text.LastIndexOf(" DEFAULT", StringComparison.Ordinal);

            return fallback >= 0 ? text[(fallback + 1)..] : text;
        }

        private static string PartitionKey(PartitionSpec specification)
        {
            var parameters = specification.PartParams.Select(p =>
                p.PartitionElem.Name != string.Empty
                    ? $"\"{p.PartitionElem.Name}\""
                    : ExpressionText.Render(p.PartitionElem.Expr));

            return $"{specification.Strategy.ToString().ToUpperInvariant()} ({string.Join(", ", parameters)})";
        }
    }
}
