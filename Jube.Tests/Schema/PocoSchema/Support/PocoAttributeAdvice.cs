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
using System.Reflection;
using Jube.Schema.Fold.Comparison.Models;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Support
{
    public sealed class PocoAttributeAdvice
    {
        private const string Indent = "        ";

        private readonly SchemaDescription expected;
        private readonly Dictionary<string, Type> classes;

        public PocoAttributeAdvice(SchemaDescription expected, Assembly data)
        {
            this.expected = expected;

            classes = data.GetTypes()
                .Where(t => t is { Namespace: PocoReader.PocoNamespace, IsClass: true } &&
                            t.GetCustomAttribute<TableAttribute>(false) != null)
                .ToDictionary(
                    t =>
                        $"{t.GetCustomAttribute<TableAttribute>(false)!.Schema ?? "public"}.{PocoReader.TableNameOf(t)}",
                    t => t, StringComparer.Ordinal);
        }

        public string Describe(SchemaDifference difference)
        {
            var heading = $"{difference.Facet} {difference.Relation} {difference.Subject}".TrimEnd() +
                          $": the migrations say {difference.Expected}, the classes say {difference.Actual}.";

            return heading + "\n" + string.Join("\n", Instruction(difference).Select(s => Indent + s));
        }

        private IEnumerable<string> Instruction(SchemaDifference difference)
        {
            var relation = expected.Relations.SingleOrDefault(r => $"{r.Schema}.{r.Name}" == difference.Relation);
            var type = classes.GetValueOrDefault(difference.Relation);
            var location = type == null
                ? $"There is no class for {difference.Relation}."
                : $"In class {type.FullName} (Jube.Data/Poco/{type.Name}.cs):";

            if (relation is { Kind: RelationKind.Partition })
            {
                var parent = classes.GetValueOrDefault($"{relation.PartitionOfSchema}.{relation.PartitionOf}");

                yield return parent == null
                    ? $"There is no class for the partitioned table {relation.PartitionOf}."
                    : $"In class {parent.FullName} (Jube.Data/Poco/{parent.Name}.cs), the partition {relation.Name}:";

                yield return PocoAttributeText.Partition(relation);

                foreach (var index in relation.Indexes.OrderBy(i => i.Name, StringComparer.Ordinal))
                {
                    yield return PocoAttributeText.Index(index, relation.Name);
                }

                yield break;
            }

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (difference.Facet)
            {
                case DifferenceFacet.Schema:
                    yield return
                        $"Add [assembly: DatabaseSchema({PocoAttributeText.Literal(difference.Subject)})] to Jube.Data/Schema/DatabaseDeclarations.cs, or remove the declaration if the migrations no longer create the schema.";

                    break;
                case DifferenceFacet.Extension:
                    yield return
                        $"Add [assembly: DatabaseExtension({PocoAttributeText.Literal(difference.Subject)})] to Jube.Data/Schema/DatabaseDeclarations.cs, or remove the declaration if the migrations no longer create the extension.";

                    break;
                case DifferenceFacet.Relation when relation == null:
                    yield return
                        $"{location} The migrations do not create this table. Delete the class, or correct its [Table(Name = ...)].";

                    break;
                case DifferenceFacet.Relation:
                    yield return
                        $"No class maps table {difference.Relation}. Add a class to Jube.Data/Poco named {relation.Name} (or any name with [Table(Name = {PocoAttributeText.Literal(relation.Name)})]), a public ITable<> property for it in Jube.Data/Context/DbContext.cs, and these attributes:";

                    foreach (var line in ClassAttributes(relation))
                    {
                        yield return "    " + line;
                    }

                    foreach (var column in relation.Columns)
                    {
                        yield return $"    property {column.Name}:";

                        foreach (var line in PocoAttributeText.Column(relation, column,
                                     relation.Columns.IndexOf(column) + 1))
                        {
                            yield return "        " + line;
                        }
                    }

                    break;
                case DifferenceFacet.RelationKind:
                case DifferenceFacet.PartitionParent:
                case DifferenceFacet.PartitionBound:
                    yield return
                        $"{location} a partition child has no class of its own: the partitioned parent states it with [TablePartition]. The migrations built {difference.Expected} and the classes say {difference.Actual}.";

                    break;
                case DifferenceFacet.PartitionKey:
                    yield return location;
                    yield return relation?.PartitionKey == null
                        ? "Remove [TablePartitionedBy]; the migrations do not partition this table."
                        : PocoAttributeText.PartitionedBy(relation);

                    break;
                case DifferenceFacet.StorageOptions:
                    yield return location;
                    yield return relation is { StorageOptions.Length: > 0 }
                        ? PocoAttributeText.Storage(relation)
                        : "Remove [TableStorage]; the migrations set no storage options.";

                    break;
                case DifferenceFacet.RelationComment:
                    yield return location;
                    yield return relation?.Comment == null
                        ? "Remove [TableComment]; the migrations set no comment on the table."
                        : PocoAttributeText.TableComment(relation);

                    break;
                case DifferenceFacet.Column:
                    foreach (var line in ColumnAdvice(difference, relation, location))
                    {
                        yield return line;
                    }

                    break;
                case DifferenceFacet.ColumnOrder:
                    yield return location;
                    yield return
                        $"Give the columns these [Column(Order = n)] positions, in this order: {difference.Expected}.";

                    break;
                case DifferenceFacet.Constraint:
                case DifferenceFacet.ConstraintDefinition:
                    yield return location;

                    var constraint = relation?.Constraints.SingleOrDefault(c => c.Name == difference.Subject);

                    if (constraint == null)
                    {
                        yield return
                            $"Remove the attribute for constraint {difference.Subject}; the migrations do not create it.";
                    }
                    else
                    {
                        yield return PocoAttributeText.Constraint(relation!, constraint);

                        if (constraint.Kind == ConstraintKind.PrimaryKey)
                        {
                            yield return
                                $"and [PrimaryKey] (or [PrimaryKey(n)] for a composite key, n from 0) on {string.Join(", ", constraint.Columns)}.";
                        }
                    }

                    break;
                case DifferenceFacet.Index:
                case DifferenceFacet.IndexDefinition:
                case DifferenceFacet.IndexComment:
                    yield return location;

                    var index = relation?.Indexes.SingleOrDefault(i => i.Name == difference.Subject);

                    yield return index == null
                        ? $"Remove [TableIndex] {difference.Subject}; the migrations do not create it."
                        : PocoAttributeText.Index(index);

                    break;
                default:
                    foreach (var line in ColumnFacetAdvice(difference, relation, location))
                    {
                        yield return line;
                    }

                    break;
            }
        }

        private static IEnumerable<string> ColumnAdvice(SchemaDifference difference, RelationDescription? relation,
            string location)
        {
            var column = relation?.Columns.SingleOrDefault(c => c.Name == difference.Subject);

            yield return location;

            if (column == null)
            {
                yield return
                    $"Property {difference.Subject} has a column attribute but the migrations create no such column. Remove the property, or correct [Column(Name = ...)].";

                yield break;
            }

            var order = relation!.Columns.IndexOf(column) + 1;

            yield return
                $"The class has no property for column {column.Name} ({column.Type}). Add one, with a C# type that reads and writes {column.Type}, and the attributes:";

            foreach (var line in PocoAttributeText.Column(relation, column, order))
            {
                yield return "    " + line;
            }

            yield return "    [Key(n)] with the next unused number, so existing preserved exports stay readable.";
            yield return
                "If the platform never writes this column, use [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = " +
                order + ")] instead and put [IgnoreMember] in place of [Key(n)].";
        }

        private static IEnumerable<string> ColumnFacetAdvice(SchemaDifference difference, RelationDescription? relation,
            string location)
        {
            var column = relation?.Columns.SingleOrDefault(c => c.Name == difference.Subject);

            yield return $"{location} property for column {difference.Subject}:";

            if (column == null)
            {
                yield return "The migrations do not create this column; remove the property or its column attributes.";

                yield break;
            }

            yield return difference.Facet switch
            {
                DifferenceFacet.ColumnType => PocoAttributeText.ColumnType(column),
                DifferenceFacet.ColumnNullability => PocoAttributeText.Nullability(column),
                DifferenceFacet.ColumnDefault => column.Default == null
                    ? "Remove [ColumnDefault]; the column has no default."
                    : PocoAttributeText.ColumnDefault(column),
                DifferenceFacet.ColumnIdentity => column.Identity == IdentityKind.None
                    ? "Remove [Identity] and [ColumnIdentity]; the column is not an identity column."
                    : "[Identity] and " + PocoAttributeText.ColumnIdentity(column),
                DifferenceFacet.ColumnGenerated => column.GeneratedExpression == null
                    ? "Remove [ColumnGenerated]; the column is not generated."
                    : PocoAttributeText.ColumnGenerated(column),
                _ => column.Comment == null
                    ? "Remove [ColumnComment]; the column has no comment."
                    : PocoAttributeText.ColumnComment(column)
            };
        }

        private IEnumerable<string> ClassAttributes(RelationDescription relation)
        {
            if (relation.Comment != null)
            {
                yield return PocoAttributeText.TableComment(relation);
            }

            if (relation.PartitionKey != null)
            {
                yield return PocoAttributeText.PartitionedBy(relation);
            }

            if (relation.StorageOptions.Length > 0)
            {
                yield return PocoAttributeText.Storage(relation);
            }

            foreach (var constraint in relation.Constraints.OrderBy(c => c.Kind)
                         .ThenBy(c => c.Name, StringComparer.Ordinal))
            {
                yield return PocoAttributeText.Constraint(relation, constraint);
            }

            foreach (var index in relation.Indexes.Where(i => i.BackingConstraint == null)
                         .OrderBy(i => i.Name, StringComparer.Ordinal))
            {
                yield return PocoAttributeText.Index(index);
            }

            foreach (var partition in expected.Relations.Where(r => r.Kind == RelationKind.Partition &&
                                                                    r.PartitionOf == relation.Name &&
                                                                    r.PartitionOfSchema == relation.Schema)
                         .OrderBy(r => r.Name, StringComparer.Ordinal))
            {
                yield return PocoAttributeText.Partition(partition);

                foreach (var index in partition.Indexes.OrderBy(i => i.Name, StringComparer.Ordinal))
                {
                    yield return PocoAttributeText.Index(index, partition.Name);
                }
            }
        }
    }
}