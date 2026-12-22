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
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Data.Reporting;
using Jube.Schema.Poco;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco.Models;
using Jube.Test.Schema.Fold;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.Poco
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class SchemaPocoJoinTests(SchemaRecordingFixture fx)
    {
        private JoinedSchema Real()
        {
            return SchemaPocoJoin.Join(fx.Description, PocoReader.Read(typeof(Jube.Data.Poco.TenantRegistry).Assembly));
        }

        [Fact]
        public void EveryDescribedRelationHasAMappedClassExceptAPartitionChild()
        {
            var joined = Real();

            joined.RelationsWithNoPoco.Should().BeEmpty(
                "a table is never silently omitted: give it a class in Jube.Data/Poco");

            joined.Relations.Where(r => r.Poco == null).Should()
                .OnlyContain(r => r.Relation.Kind == RelationKind.Partition);
        }

        [Fact]
        public void ANewTableWithNoClassIsReportedByName()
        {
            var description = FoldSql.Fold("""CREATE TABLE "Mapped" ("Id" integer)""",
                """CREATE TABLE "Forgotten" ("Id" integer)""");

            var pocos = ImmutableArray.Create(new PocoTable("Mapped", "Jube.Data.Poco", "Mapped",
                "Jube.Data/Poco/Mapped.cs", []));

            SchemaPocoJoin.Join(description, pocos).RelationsWithNoPoco.Should().Equal("Forgotten");
        }

        [Fact]
        public void APartitionChildNeedsNoClassAndIsExplained()
        {
            var description = FoldSql.Fold(
                """CREATE TABLE "H" ("Key" text) PARTITION BY HASH ("Key")""",
                """CREATE TABLE "H_0" PARTITION OF "H" FOR VALUES WITH (modulus 1, remainder 0)""");

            var pocos = ImmutableArray.Create(new PocoTable("H", "Jube.Data.Poco", "H", "Jube.Data/Poco/H.cs", []));

            var joined = SchemaPocoJoin.Join(description, pocos);

            joined.RelationsWithNoPoco.Should().BeEmpty();
            joined.Relations.Single(r => r.Relation.Name == "H_0").NoPocoExplanation.Should().Contain("partition");
        }

        [Fact]
        public void NoAssociationNamesAColumnOrATableTheMigrationsDoNotCreate()
        {
            Real().BrokenAssociations.Should().BeEmpty(
                "an association that names a column or a table the migrations do not create cannot be joined: point it at the real key, or remove the [Association] and keep the property only if something carries data in it");
        }

        [Fact]
        public void EveryOtherAssociationBecomesAMappedRelationshipBetweenDescribedColumns()
        {
            var joined = Real();
            var columns = joined.Relations.ToDictionary(r => r.Relation.Name,
                r => r.Relation.Columns.Select(c => c.Name).ToHashSet(),
                StringComparer.Ordinal);

            joined.MappedRelationships.Should().NotBeEmpty();
            joined.MappedRelationships.Should().OnlyContain(m =>
                m.FromColumns.All(c => columns[m.FromTable].Contains(c)) &&
                m.ToColumns.All(c => columns[m.ToTable].Contains(c)) &&
                m.FromColumns.Length == m.ToColumns.Length);
        }

        [Fact]
        public void AnAssociationPropertyThatIsAlsoMarkedAsAColumnIsPinned()
        {
            var pocos = PocoReader.Read(typeof(Jube.Data.Poco.TenantRegistry).Assembly);

            pocos.SelectMany(p =>
                    p.Associations.Where(a => a.AlsoDeclaredAsColumn).Select(a => $"{p.TypeName}.{a.Property}"))
                .Should().Equal("UserRegistryApiKey.UserRegistry");
        }

        [Fact]
        public void TheDeniedFlagOfEveryRelationIsTheValidatorsOwnAnswer()
        {
            var joined = Real();

            joined.Relations.Should().OnlyContain(r =>
                r.DeniedToDynamicSql == PostgresSqlValidator.IsDeniedRelation(r.Relation.Name));
            joined.Relations.Count(r => r.DeniedToDynamicSql).Should().BeGreaterThan(100);
            joined.Relations.Single(r => r.Relation.Name == "UserRegistry").DeniedToDynamicSql.Should().BeTrue();
            joined.Relations.Single(r => r.Relation.Name == "Case").DeniedToDynamicSql.Should().BeFalse();
            PostgresSqlValidator.IsDeniedRelation("GraphEdgeEvent_202611").Should().BeTrue();
        }

        [Fact]
        public void TheValidatorsListOfDeniedRelationsIsNotCopiedIntoTheSchemaLibrary()
        {
            var directory = Path.Combine(Security.PenTest.PenTestPaths.RepositoryRoot, "Jube.Schema");

            var copies = Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal))
                .Where(f => File.ReadAllText(f).Contains("\"UserRegistryVersion\"", StringComparison.Ordinal)).ToList();

            copies.Should()
                .BeEmpty("the denied list is read from PostgresSqlValidator.IsDeniedRelation and nowhere else");
        }
    }
}