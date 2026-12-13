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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Jube.Schema.Recording.Models;
using Jube.Schema.Statements;
using Jube.Schema.Statements.Models;
using Jube.Test.Schema.Recording.Models;
using PgSqlParser;

namespace Jube.Test.Schema.Recording
{
    public static class SampleTableFold
    {
        private static readonly Regex literal = new("'([^']{4,})'", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

        private static readonly Regex word = new("[A-Za-z]{5,}", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

        public static SampleTables Fold(IReadOnlyList<RecordedMigration> migrations)
        {
            var columns = new Dictionary<string, List<SampleColumn>>(StringComparer.Ordinal);
            var complex = new HashSet<string>(StringComparer.Ordinal);
            var doBlocks = new List<string>();

            foreach (var statement in migrations.SelectMany(m => m.Statements))
            {
                var parsed = PgSqlParser.Parser.Parse(statement.Text);

                if (parsed.Error != null || parsed.Value == null)
                {
                    continue;
                }

                foreach (var raw in parsed.Value.Stmts)
                {
                    Apply(raw.Stmt, statement.Text, columns, complex, doBlocks);
                }
            }

            foreach (var name in columns.Keys.Where(n => doBlocks.Any(b => Mentions(b, n))))
            {
                complex.Add(name);
            }

            return new SampleTables(columns, complex);
        }

        private static bool Mentions(string doBlock, string table)
        {
            if (doBlock.Contains(table, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return literal.Matches(doBlock).SelectMany(m => word.Matches(m.Groups[1].Value))
                .Any(w => table.Contains(w.Value, StringComparison.OrdinalIgnoreCase));
        }

        private static void Apply(Node node, string text, Dictionary<string, List<SampleColumn>> columns,
            HashSet<string> complex, List<string> doBlocks)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (node.NodeCase)
            {
                case Node.NodeOneofCase.CreateStmt:
                    Create(node.CreateStmt, columns, complex);

                    break;
                case Node.NodeOneofCase.AlterTableStmt:
                    Alter(node.AlterTableStmt, columns, complex);

                    break;
                case Node.NodeOneofCase.RenameStmt:
                    complex.Add(node.RenameStmt.Relation?.Relname ?? string.Empty);

                    break;
                case Node.NodeOneofCase.DropStmt:
                    foreach (var item in node.DropStmt.Objects)
                    {
                        foreach (var part in item.List?.Items ?? [])
                        {
                            complex.Add(part.String?.Sval ?? string.Empty);
                        }
                    }

                    break;
                case Node.NodeOneofCase.DoStmt:
                    var body = node.DoStmt.Args.First(a => a.DefElem.Defname == "as").DefElem.Arg.String.Sval;

                    var features = DoBlockAnalyser.Analyse(body).Features;

                    if ((features & (DoBlockFeatures.Alter | DoBlockFeatures.Drop | DoBlockFeatures.Create)) != 0)
                    {
                        doBlocks.Add(text);
                    }

                    break;
            }
        }

        private static void Create(CreateStmt create, Dictionary<string, List<SampleColumn>> columns,
            HashSet<string> complex)
        {
            var name = create.Relation.Relname;

            if (create.Relation.Relpersistence == "t")
            {
                return;
            }

            if (create.Partbound != null || create.InhRelations.Count > 0 || create.Partspec != null)
            {
                complex.Add(name);
            }

            List<SampleColumn> list =
            [
                .. create.TableElts.Where(e => e.NodeCase == Node.NodeOneofCase.ColumnDef)
                    .Select(e => Column(e.ColumnDef))
            ];

            foreach (var element in create.TableElts.Where(e => e.NodeCase == Node.NodeOneofCase.Constraint))
            {
                MarkPrimaryKey(element.Constraint, list);
            }

            columns[name] = list;
        }

        private static void Alter(AlterTableStmt alter, Dictionary<string, List<SampleColumn>> columns,
            HashSet<string> complex)
        {
            var name = alter.Relation.Relname;

            foreach (var command in alter.Cmds.Select(c => c.AlterTableCmd))
            {
                if (!columns.TryGetValue(name, out var list))
                {
                    complex.Add(name);

                    continue;
                }

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (command.Subtype)
                {
                    case AlterTableType.AtAddColumn:
                        list.Add(Column(command.Def.ColumnDef));

                        break;
                    case AlterTableType.AtAddConstraint:
                        MarkPrimaryKey(command.Def.Constraint, list);

                        break;
                    default:
                        complex.Add(name);

                        break;
                }
            }
        }

        private static SampleColumn Column(ColumnDef definition)
        {
            var names = definition.TypeName.Names.Select(n => n.String.Sval).ToList();
            var type = string.Join(".", names.Where(n => n != "pg_catalog"));

            var length = definition.TypeName.Typmods.Count == 1 && type is "varchar" or "bpchar"
                ? definition.TypeName.Typmods[0].AConst?.Ival?.Ival
                : null;

            if (definition.TypeName.ArrayBounds.Count > 0)
            {
                type = "ARRAY";
            }

            var notNull = definition.Constraints.Any(c => c.Constraint.Contype is ConstrType.ConstrNotnull
                or ConstrType.ConstrPrimary);

            return new SampleColumn(definition.Colname, type, length, notNull);
        }

        private static void MarkPrimaryKey(Constraint? constraint, List<SampleColumn> list)
        {
            if (constraint?.Contype != ConstrType.ConstrPrimary)
            {
                return;
            }

            foreach (var key in constraint.Keys.Select(k => k.String.Sval))
            {
                var index = list.FindIndex(c => c.Name == key);

                if (index >= 0)
                {
                    list[index] = list[index] with { NotNull = true };
                }
            }
        }
    }
}