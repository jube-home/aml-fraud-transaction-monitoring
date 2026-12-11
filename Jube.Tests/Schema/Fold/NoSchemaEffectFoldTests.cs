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
using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class NoSchemaEffectFoldTests
    {
        private static FoldOutcome Outcome(string sql)
        {
            return new SchemaFold().Apply(new FoldStatement(1, "M", 1, sql));
        }

        [Theory]
        [InlineData("""INSERT INTO "T" VALUES (1)""")]
        [InlineData("""UPDATE "T" SET "a" = 1""")]
        [InlineData("""DELETE FROM "T" """)]
        [InlineData("SELECT 1")]
        [InlineData("ANALYZE")]
        [InlineData("CREATE TEMP TABLE x (a int)")]
        [InlineData("CREATE TEMP TABLE x ON COMMIT DROP AS SELECT 1")]
        [InlineData("CREATE OR REPLACE FUNCTION pg_temp.f() RETURNS int LANGUAGE sql AS 'SELECT 1'")]
        [InlineData("DROP FUNCTION IF EXISTS pg_temp.f()")]
        public void StatementsThatNeverChangeTheDescribedSchemaAreCountedAndNotReported(string sql)
        {
            var fold = new SchemaFold();

            fold.Apply(new FoldStatement(1, "M", 1, sql)).Should().Be(FoldOutcome.NoSchemaEffect);
            fold.Describe().Unhandled.Should().BeEmpty();
            fold.Describe().Counts.Should().Contain(c => c.Name.StartsWith("NoSchemaEffect:"));
        }

        [Fact]
        public void EveryStatementIsAccountedForInTheCountsByOutcome()
        {
            var fold = new SchemaFold();

            fold.Apply(new FoldStatement(1, "M", 1, """CREATE TABLE "T" ("a" int); INSERT INTO "T" VALUES (1); ALTER TABLE "Nope" ADD x int; DO $$ BEGIN NULL; END $$"""));

            var counts = fold.Describe().Counts.ToDictionary(c => c.Name, c => c.Count);

            counts["Statements:Applied"].Should().Be(1);
            counts["Statements:NoSchemaEffect"].Should().Be(1);
            counts["Statements:Unhandled"].Should().Be(1);
            counts["Statements:Pending"].Should().Be(1);
        }

        [Fact]
        public void AnIfNotExistsThatFindsTheObjectIsCountedAsAlreadySatisfied()
        {
            var fold = new SchemaFold();

            fold.Apply(new FoldStatement(1, "M", 1, """CREATE TABLE "T" ("a" int)"""));

            fold.Apply(new FoldStatement(1, "M", 2, """CREATE TABLE IF NOT EXISTS "T" ("a" int)""")).Should()
                .Be(FoldOutcome.NoSchemaEffect);

            fold.Describe().Counts.Should().Contain(c => c.Name == "NoSchemaEffect:AlreadySatisfied" && c.Count == 1);
        }
    }
}
