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
using Jube.Schema.Fold.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class UnhandledStatementFoldTests
    {
        [Fact]
        public void AnUnhandledStatementNamesTheMigrationTheStatementAndWhyAndTheFoldGoesOn()
        {
            var description = FoldSql.FoldMigrations(
                (1, "First", ["""CREATE TABLE "T" ("a" int)"""]),
                (2, "Second", [
                    """ALTER TABLE "T" ADD COLUMN "b" int""", """ALTER TABLE "Ghost" ADD COLUMN "c" int""",
                    """ALTER TABLE "T" ADD COLUMN "d" int"""
                ]));

            description.Relation("T").ColumnNames().Should().Equal("a", "b", "d");

            var item = description.Unhandled.Should().ContainSingle().Subject;

            item.MigrationVersion.Should().Be(2);
            item.MigrationName.Should().Be("Second");
            item.RecordedOrdinal.Should().Be(2);
            item.PositionInRecordedText.Should().Be(1);
            item.Kind.Should().Be(UnhandledKind.UnknownRelation);
            item.Detail.Should().Be("public.Ghost");
            item.TextStart.Should().StartWith("ALTER TABLE \"Ghost\"");
        }

        [Fact]
        public void AStatementPositionInsideOneRecordedTextIsReported()
        {
            var description =
                FoldSql.Fold(
                    """CREATE TABLE "T" ("a" int); ALTER TABLE "Ghost" ADD COLUMN "c" int; DROP TABLE "Nope" """);

            description.Unhandled.Select(u => u.PositionInRecordedText).Should().Equal(2, 3);
        }

        [Fact]
        public void StatementKindsTheFoldDoesNotModelAreReportedByNodeType()
        {
            var description = FoldSql.Fold("CREATE VIEW v AS SELECT 1", "GRANT SELECT ON TABLE pg_class TO PUBLIC",
                "CREATE OR REPLACE FUNCTION f() RETURNS int LANGUAGE sql AS 'SELECT 1'", "CREATE SEQUENCE s",
                "CREATE TABLE x AS SELECT 1", "DROP VIEW v", "DROP FUNCTION f()");

            description.Unhandled.Select(u => u.Kind).Should().Equal(UnhandledKind.UnsupportedStatement,
                UnhandledKind.UnsupportedStatement, UnhandledKind.UnsupportedStatement,
                UnhandledKind.UnsupportedStatement, UnhandledKind.UnsupportedStatement,
                UnhandledKind.UnsupportedDrop, UnhandledKind.UnsupportedDrop);

            description.Unhandled[0].Detail.Should().Be("ViewStmt");
            description.Unhandled[2].Detail.Should().Be("CREATE FUNCTION f");
        }

        [Fact]
        public void TextThatDoesNotParseIsReportedAsUnparseableAndNeverThrows()
        {
            var description = FoldSql.Fold("CREATE TABLE (", """CREATE TABLE "T" ("a" int)""");

            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.Unparseable);
            description.Relation("T").ColumnNames().Should().Equal("a");
        }

        [Fact]
        public void AnythingAnUnhandledStatementWouldHaveCreatedLeadsToFurtherUnhandledEntriesNotToSilence()
        {
            var description = FoldSql.Fold("CREATE TABLE t () INHERITS (u)", "COMMENT ON TABLE t IS 'x'");

            description.Unhandled.Select(u => u.Kind).Should().Equal(UnhandledKind.UnsupportedConstruct,
                UnhandledKind.UnknownRelation);
        }
    }
}