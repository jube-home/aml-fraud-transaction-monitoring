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
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using Xunit;

namespace Jube.Test.Schema.PocoSchema
{
    [Trait("Category", "Unit")]
    public sealed class SchemaAttributeInertnessTests
    {
        private static readonly Type[] schemaTypes =
            [.. typeof(ColumnTypeAttribute).Assembly.GetTypes().Where(t => t.Namespace == "Jube.Data.Schema")];

        private static readonly Type[] attributes = [.. schemaTypes.Where(t => typeof(Attribute).IsAssignableFrom(t))];

        [Fact]
        public void EveryHouseSchemaAttributeDerivesFromSystemAttributeAndNeverFromALinqToDbMappingAttribute()
        {
            attributes.Should().NotBeEmpty();

            attributes.Should().OnlyContain(t =>
                t.BaseType == typeof(Attribute) && !typeof(MappingAttribute).IsAssignableFrom(t));
        }

        [Fact]
        public void EveryHouseSchemaAttributeIsSealedAndCarriesDataAndNoBehaviour()
        {
            foreach (var type in attributes)
            {
                type.IsSealed.Should().BeTrue(type.Name);

                var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                                              BindingFlags.Static |
                                              BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName).ToList();

                methods.Should().BeEmpty($"{type.Name} must hold data only");
            }
        }

        [Fact]
        public void EveryHouseSchemaAttributeStatesWhereItAppliesAndIsNotInherited()
        {
            foreach (var type in attributes)
            {
                var usage = type.GetCustomAttribute<AttributeUsageAttribute>(false);

                usage.Should().NotBeNull(type.Name);
                usage!.Inherited.Should().BeFalse(type.Name);
            }
        }

        [Fact]
        public void ExactlyTheClassPropertyAndAssemblyAttributesTheReaderConsumesAreDeclaredAndNoneMore()
        {
            attributes.Select(t => t.Name).Order(StringComparer.Ordinal).Should().Equal(
                "CheckConstraintAttribute", "ColumnCommentAttribute", "ColumnDefaultAttribute",
                "ColumnGeneratedAttribute",
                "ColumnIdentityAttribute", "ColumnTypeAttribute", "DatabaseExtensionAttribute",
                "DatabaseSchemaAttribute",
                "ForeignKeyConstraintAttribute", "PrimaryKeyConstraintAttribute", "TableCommentAttribute",
                "TableIndexAttribute", "TablePartitionAttribute", "TablePartitionedByAttribute",
                "TableStorageAttribute", "UniqueConstraintAttribute");
        }
    }
}