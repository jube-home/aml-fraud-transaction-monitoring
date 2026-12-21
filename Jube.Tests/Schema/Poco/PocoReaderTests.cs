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
using Jube.Schema.Poco;
using Jube.Schema.Poco.Models;
using Jube.Test.Schema.Poco.Synthetic;
using LinqToDB.Mapping;
using Xunit;

namespace Jube.Test.Schema.Poco
{
    [Trait("Category", "Unit")]
    public sealed class PocoReaderTests
    {
        private static readonly System.Collections.Immutable.ImmutableArray<PocoTable> synthetic =
            PocoReader.Read(typeof(PocoReaderTests).Assembly, "Jube.Test.Schema.Poco.Synthetic");

        [Fact]
        public void EveryClassMarkedAsATableInTheDataAssemblyIsReadOnceWithItsSourceFile()
        {
            var data = typeof(Jube.Data.Poco.TenantRegistry).Assembly;
            var expected = data.GetTypes().Count(t => t is { Namespace: "Jube.Data.Poco", IsClass: true } &&
                                                      t.GetCustomAttributes(typeof(TableAttribute), false).Length > 0);

            var read = PocoReader.Read(data);

            read.Length.Should().Be(expected).And.BeGreaterThan(380);
            read.Select(p => p.TypeName).Should().OnlyHaveUniqueItems();
            read.Select(p => p.SourceFile).Should()
                .OnlyContain(f => f.StartsWith("Jube.Data/Poco/", System.StringComparison.Ordinal));
        }

        [Fact]
        public void EveryPocoSourceFileNamedByTheReaderExistsInTheRepository()
        {
            var root = Security.PenTest.PenTestPaths.RepositoryRoot;

            PocoReader.Read(typeof(Jube.Data.Poco.TenantRegistry).Assembly)
                .Where(p => !System.IO.File.Exists(System.IO.Path.Combine(root, p.SourceFile)))
                .Select(p => p.SourceFile).Should().BeEmpty();
        }

        [Fact]
        public void ATableNameComesFromTheTableAttributeOrTheClassAndIsCutAtSixtyThreeCharacters()
        {
            synthetic.Single(p => p.TypeName == nameof(SyntheticParent)).TableName.Should().Be("SyntheticParent");
            synthetic.Single(p => p.TypeName == nameof(SyntheticChild)).TableName.Should().Be("SyntheticChildTable");

            var longName = synthetic.Single(p => p.TypeName == nameof(SyntheticLongName)).TableName;

            const string declared = "ATableWhoseNameIsLongerThanSixtyThreeCharactersSoPostgresTruncatesIt";

            longName.Should().HaveLength(63).And.Be(declared[..63]);
        }

        [Fact]
        public void AnAssociationRecordsItsKeysItsTargetAndWhetherItIsOneOrMany()
        {
            var parent = synthetic.Single(p => p.TypeName == nameof(SyntheticParent)).Associations.Single();
            var child = synthetic.Single(p => p.TypeName == nameof(SyntheticChild)).Associations
                .First(a => a.Property == "Parent");

            parent.Cardinality.Should().Be(AssociationCardinality.ToMany);
            parent.TargetTable.Should().Be("SyntheticChildTable");
            parent.ThisKeys.Should().Equal("Id");
            parent.OtherKeys.Should().Equal("ParentId");
            child.Cardinality.Should().Be(AssociationCardinality.ToOne);
            child.TargetTable.Should().Be("SyntheticParent");
        }

        [Fact]
        public void AnAssociationPropertyThatIsAlsoMarkedAsAColumnIsReported()
        {
            var child = synthetic.Single(p => p.TypeName == nameof(SyntheticChild));

            child.Associations.Single(a => a.Property == "AlsoAColumn").AlsoDeclaredAsColumn.Should().BeTrue();
            child.Associations.Single(a => a.Property == "Parent").AlsoDeclaredAsColumn.Should().BeFalse();
        }
    }
}