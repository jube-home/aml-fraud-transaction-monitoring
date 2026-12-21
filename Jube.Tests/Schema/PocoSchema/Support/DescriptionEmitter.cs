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
using System.Reflection.Emit;
using Jube.Data.Schema;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Support
{
    public static class DescriptionEmitter
    {
        public const string Namespace = "Jube.Data.Poco";

        public static Assembly Emit(SchemaDescription description)
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Jube.Test.EmittedPocos"),
                AssemblyBuilderAccess.RunAndCollect);

            var module = assembly.DefineDynamicModule("Jube.Test.EmittedPocos");

            foreach (var schema in description.Schemas)
            {
                assembly.SetCustomAttribute(Attribute(typeof(DatabaseSchemaAttribute), [schema]));
            }

            foreach (var extension in description.Extensions)
            {
                assembly.SetCustomAttribute(Attribute(typeof(DatabaseExtensionAttribute), [extension]));
            }

            var index = 0;

            foreach (var relation in description.Relations.Where(r => r.Kind != RelationKind.Partition))
            {
                var type = module.DefineType(Namespace + ".Emitted" + index++,
                    TypeAttributes.Public | TypeAttributes.Class);

                Table(type, relation);

                foreach (var partition in description.Relations.Where(r => r.Kind == RelationKind.Partition &&
                                                                           r.PartitionOf == relation.Name &&
                                                                           r.PartitionOfSchema == relation.Schema))
                {
                    Partition(type, partition);
                }

                var position = 0;

                foreach (var column in relation.Columns)
                {
                    Property(type, "P" + position, relation, column, ++position);
                }

                type.CreateType();
            }

            return assembly;
        }

        private static void Partition(TypeBuilder type, RelationDescription partition)
        {
            var named = new List<(string, object)> { ("Storage", partition.StorageOptions.ToArray()) };

            if (partition.Comment != null)
            {
                named.Add(("Comment", partition.Comment));
            }

            type.SetCustomAttribute(Attribute(typeof(TablePartitionAttribute),
                [partition.Name, partition.PartitionBound!],
                [.. named]));

            foreach (var index in partition.Indexes)
            {
                type.SetCustomAttribute(IndexAttribute(index, ("Partition", partition.Name)));
            }
        }

        private static CustomAttributeBuilder IndexAttribute(IndexDescription index, params (string, object)[] extra)
        {
            var named = new List<(string, object)>
            {
                ("Unique", index.Unique), ("Method", index.Method), ("Include", index.Include.ToArray()),
                ("NullsNotDistinct", index.NullsNotDistinct)
            };

            if (index.Predicate != null)
            {
                named.Add(("Predicate", index.Predicate));
            }

            if (index.Comment != null)
            {
                named.Add(("Comment", index.Comment));
            }

            named.AddRange(extra);

            return Attribute(typeof(TableIndexAttribute),
                [index.Name, index.Keys.Select(PocoIndexKeyText.Format).ToArray()], [.. named]);
        }

        private static void Table(TypeBuilder type, RelationDescription relation)
        {
            type.SetCustomAttribute(Attribute(typeof(TableAttribute), [],
                ("Name", relation.Name), ("Schema", relation.Schema)));

            if (relation.Comment != null)
            {
                type.SetCustomAttribute(Attribute(typeof(TableCommentAttribute), [relation.Comment]));
            }

            if (relation.PartitionKey != null)
            {
                type.SetCustomAttribute(Attribute(typeof(TablePartitionedByAttribute), [relation.PartitionKey]));
            }

            if (relation.StorageOptions.Length > 0)
            {
                type.SetCustomAttribute(Attribute(typeof(TableStorageAttribute), [relation.StorageOptions.ToArray()]));
            }

            foreach (var constraint in relation.Constraints)
            {
                var backing = relation.Indexes.SingleOrDefault(i => i.BackingConstraint == constraint.Name);

                var include = backing?.Include.ToArray() ?? [];

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (constraint.Kind)
                {
                    case ConstraintKind.PrimaryKey:
                        type.SetCustomAttribute(Attribute(typeof(PrimaryKeyConstraintAttribute), [constraint.Name],
                            ("Deferrable", constraint.Deferrable), ("InitiallyDeferred", constraint.InitiallyDeferred),
                            ("Include", include)));

                        break;
                    case ConstraintKind.Unique:
                        type.SetCustomAttribute(Attribute(typeof(UniqueConstraintAttribute),
                            [constraint.Name, constraint.Columns.ToArray()], ("Deferrable", constraint.Deferrable),
                            ("InitiallyDeferred", constraint.InitiallyDeferred), ("Include", include)));

                        break;
                    case ConstraintKind.ForeignKey:
                        type.SetCustomAttribute(Attribute(typeof(ForeignKeyConstraintAttribute),
                            [
                                constraint.Name, constraint.Columns.ToArray(), constraint.ReferencedTable!,
                                constraint.ReferencedColumns.ToArray()
                            ],
                            ("ReferencedSchema", constraint.ReferencedSchema!),
                            ("OnDelete", Action(constraint.OnDelete)),
                            ("OnUpdate", Action(constraint.OnUpdate)), ("MatchFull", constraint.MatchFull),
                            ("Deferrable", constraint.Deferrable), ("InitiallyDeferred", constraint.InitiallyDeferred),
                            ("NotValid", !constraint.Validated)));

                        break;
                    default:
                        type.SetCustomAttribute(Attribute(typeof(CheckConstraintAttribute),
                            [constraint.Name, constraint.Expression!], ("Deferrable", constraint.Deferrable),
                            ("InitiallyDeferred", constraint.InitiallyDeferred), ("NotValid", !constraint.Validated)));

                        break;
                }
            }

            foreach (var index in relation.Indexes.Where(i => i.BackingConstraint == null))
            {
                type.SetCustomAttribute(IndexAttribute(index));
            }
        }

        private static void Property(TypeBuilder type, string name, RelationDescription relation,
            ColumnDescription column, int position)
        {
            var field = type.DefineField("_" + name, typeof(string), FieldAttributes.Private);
            var property = type.DefineProperty(name, PropertyAttributes.None, typeof(string), null);

            const MethodAttributes accessor = MethodAttributes.Public | MethodAttributes.SpecialName |
                                              MethodAttributes.HideBySig;

            var getter = type.DefineMethod("get_" + name, accessor, typeof(string), Type.EmptyTypes);
            var get = getter.GetILGenerator();

            get.Emit(OpCodes.Ldarg_0);
            get.Emit(OpCodes.Ldfld, field);
            get.Emit(OpCodes.Ret);

            var setter = type.DefineMethod("set_" + name, accessor, null, [typeof(string)]);
            var set = setter.GetILGenerator();

            set.Emit(OpCodes.Ldarg_0);
            set.Emit(OpCodes.Ldarg_1);
            set.Emit(OpCodes.Stfld, field);
            set.Emit(OpCodes.Ret);

            property.SetGetMethod(getter);
            property.SetSetMethod(setter);

            property.SetCustomAttribute(Attribute(typeof(ColumnAttribute), [], ("Name", column.Name),
                ("Order", position)));

            property.SetCustomAttribute(Attribute(typeof(ColumnTypeAttribute), [column.Type]));

            property.SetCustomAttribute(column.NotNull
                ? Attribute(typeof(NotNullAttribute), [])
                : Attribute(typeof(NullableAttribute), []));

            var key = relation.Constraints.FirstOrDefault(c => c.Kind == ConstraintKind.PrimaryKey)?.Columns
                .IndexOf(column.Name) ?? -1;

            if (key >= 0)
            {
                property.SetCustomAttribute(Attribute(typeof(PrimaryKeyAttribute), [key]));
            }

            if (column.Identity != IdentityKind.None)
            {
                property.SetCustomAttribute(Attribute(typeof(IdentityAttribute), []));

                property.SetCustomAttribute(Attribute(typeof(ColumnIdentityAttribute),
                [
                    column.Identity == IdentityKind.Always ? IdentityGeneration.Always : IdentityGeneration.ByDefault
                ]));
            }

            if (column.Default != null)
            {
                property.SetCustomAttribute(Attribute(typeof(ColumnDefaultAttribute), [column.Default]));
            }

            if (column.GeneratedExpression != null)
            {
                property.SetCustomAttribute(Attribute(typeof(ColumnGeneratedAttribute), [column.GeneratedExpression]));
            }

            if (column.Comment != null)
            {
                property.SetCustomAttribute(Attribute(typeof(ColumnCommentAttribute), [column.Comment]));
            }
        }

        private static ReferentialAction Action(ForeignKeyAction action)
        {
            return action switch
            {
                ForeignKeyAction.Restrict => ReferentialAction.Restrict,
                ForeignKeyAction.Cascade => ReferentialAction.Cascade,
                ForeignKeyAction.SetNull => ReferentialAction.SetNull,
                ForeignKeyAction.SetDefault => ReferentialAction.SetDefault,
                _ => ReferentialAction.NoAction
            };
        }

        private static CustomAttributeBuilder Attribute(Type type, object[] arguments,
            params (string Property, object Value)[] named)
        {
            var constructor = type.GetConstructors().Single(c => c.GetParameters().Length == arguments.Length ||
                                                                 c.GetParameters().Any(p =>
                                                                     p.GetCustomAttribute<ParamArrayAttribute>() !=
                                                                     null));

            return new CustomAttributeBuilder(constructor, arguments,
                [.. named.Select(n => type.GetProperty(n.Property)!)],
                [.. named.Select(n => n.Value)]);
        }
    }
}