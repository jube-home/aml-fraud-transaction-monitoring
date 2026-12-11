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

using FluentAssertions;
using Jube.Schema.Fold.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class PartitionFoldTests
    {
        [Fact]
        public void APartitionedTableIsMarkedWithItsKeyAndAChildIsRecordedAsAChildOfItsParent()
        {
            var description = FoldSql.Fold(
                """CREATE TABLE "P" ("k" text NOT NULL, "v" int) PARTITION BY HASH ("k")""",
                """CREATE TABLE "P_0" PARTITION OF "P" FOR VALUES WITH (MODULUS 4, REMAINDER 0) WITH (fillfactor = 70)""",
                """CREATE TABLE public."P_default" PARTITION OF public."P" DEFAULT""");

            var parent = description.Relation("P");
            var child = description.Relation("P_0");

            parent.Kind.Should().Be(RelationKind.PartitionedTable);
            parent.PartitionKey.Should().Be("HASH (\"k\")");
            child.Kind.Should().Be(RelationKind.Partition);
            child.PartitionOf.Should().Be("P");
            child.PartitionOfSchema.Should().Be("public");
            child.PartitionBound.Should().Be("FOR VALUES WITH (MODULUS 4, REMAINDER 0)");
            child.StorageOptions.Should().Equal("fillfactor=70");
            description.Relation("P_default").PartitionBound.Should().Be("DEFAULT");
        }

        [Fact]
        public void ARangePartitionKeepsItsBounds()
        {
            var description = FoldSql.Fold("""CREATE TABLE "E" ("at" timestamp) PARTITION BY RANGE ("at")""",
                """CREATE TABLE "E_202601" PARTITION OF "E" FOR VALUES FROM ('2026-01-01') TO ('2026-02-01')""");

            description.Relation("E").PartitionKey.Should().Be("RANGE (\"at\")");
            description.Relation("E_202601").PartitionBound.Should().Contain("FROM").And.Contain("2026-01-01");
        }

        [Fact]
        public void AnIndexOnAPartitionIsKeptOnThePartition()
        {
            var description = FoldSql.Fold("""CREATE TABLE "P" ("k" text) PARTITION BY HASH ("k")""",
                """CREATE TABLE "P_0" PARTITION OF "P" FOR VALUES WITH (MODULUS 2, REMAINDER 0)""",
                """CREATE INDEX "IX_P_0" ON "P_0" ("k")""");

            description.Relation("P_0").Indexes.Should().ContainSingle(i => i.Name == "IX_P_0");
            description.Unhandled.Should().BeEmpty();
        }
    }
}
