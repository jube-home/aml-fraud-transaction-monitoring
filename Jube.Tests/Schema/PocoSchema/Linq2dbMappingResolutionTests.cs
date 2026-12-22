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

using System.Linq;
using FluentAssertions;
using Jube.Test.Schema.PocoSchema.Probe;
using LinqToDB.Mapping;
using Xunit;

namespace Jube.Test.Schema.PocoSchema
{
    [Trait("Category", "Unit")]
    public sealed class Linq2dbMappingResolutionTests
    {
        private static ColumnDescriptor Column<T>(string name)
        {
            return MappingSchema.Default.GetEntityDescriptor(typeof(T)).Columns.Single(c => c.ColumnName == name);
        }

        [Fact]
        public void WithNoAttributeAReferenceTypeCanBeNullAndANonNullableValueTypeCannot()
        {
            Column<ProbeBase>("Name").CanBeNull.Should().BeTrue();
            Column<ProbeBase>("CreatedDate").CanBeNull.Should().BeFalse();
            Column<ProbeBase>("Amount").CanBeNull.Should().BeTrue();
        }

        [Fact]
        public void NotNullAndNullableOverrideTheClrTypeInBothDirectionsWhicheverTypeThePropertyHas()
        {
            Column<ProbeNullability>("Name").CanBeNull.Should().BeFalse();
            Column<ProbeNullability>("Amount").CanBeNull.Should().BeFalse();
            Column<ProbeNullability>("Payload").CanBeNull.Should().BeFalse();
            Column<ProbeNullability>("CreatedDate").CanBeNull.Should().BeTrue();
            Column<ProbeNullability>("Flag").CanBeNull.Should().BeTrue();
            Column<ProbeBase>("Flag").CanBeNull.Should().BeFalse();
            Column<ProbeBase>("Note").CanBeNull.Should().BeTrue();
        }

        [Fact]
        public void PrimaryKeyAndIdentityAreResolvedFromTheirOwnAttributesAndAColumnWithNeitherIsNeither()
        {
            Column<ProbeBase>("Id").IsPrimaryKey.Should().BeTrue();
            Column<ProbeBase>("Id").IsIdentity.Should().BeTrue();
            Column<ProbeNoKey>("Id").IsPrimaryKey.Should().BeFalse();
            Column<ProbeNoKey>("Id").IsIdentity.Should().BeFalse();
        }

        [Fact]
        public void TheOrderPropertyDoesNotReorderTheColumnsOfTheEntityDescriptor()
        {
            MappingSchema.Default.GetEntityDescriptor(typeof(ProbeOrdered)).Columns.Select(c => c.ColumnName).Should()
                .Equal(
                    MappingSchema.Default.GetEntityDescriptor(typeof(ProbeBase)).Columns.Select(c => c.ColumnName));
        }

        [Fact]
        public void TheHouseAttributesLeaveEveryColumnOfTheEntityDescriptorAsTheSameFlagsWouldGiveItWithoutThem()
        {
            var house = MappingSchema.Default.GetEntityDescriptor(typeof(ProbeHouse)).Columns;

            house.Select(c => c.DbType).Should().OnlyContain(t => t == null,
                "[ColumnType] is not read by linq2db, only [Column(DbType)] is");
            house.Single(c => c.ColumnName == "Name").CanBeNull.Should().BeFalse();
            house.Single(c => c.ColumnName == "Id").IsPrimaryKey.Should().BeTrue();
            house.Select(c => c.ColumnName).Should().Equal("Id", "Name", "Note", "Amount", "CreatedDate", "RowGuid",
                "Flag", "Payload");
        }

        [Fact]
        public void LinqToDbDbTypeIsReadFromColumnOnlyWhichIsWhyTheExactTypeIsNotStatedThatWay()
        {
            Column<ProbeLinqDbType>("Name").DbType.Should().Be("character varying(255)");
            Column<ProbeBase>("Name").DbType.Should().BeNull();
        }
    }
}