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
using Jube.Schema.Statements.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class DoBlockPendingFoldTests
    {
        private const string CommentBlock = """
                                            DO $$
                                            BEGIN
                                                IF to_regclass('public."T"') IS NOT NULL THEN
                                                    EXECUTE format('COMMENT ON TABLE %I IS %L', 'T', 'from a block');
                                                END IF;
                                            END $$
                                            """;

        private const string RenameBlock = """
                                           DO $$
                                           BEGIN
                                               EXECUTE 'ALTER TABLE "T" RENAME TO "U"';
                                           END $$
                                           """;

        [Fact]
        public void ADoBlockIsPassedOverAndRecordedAsAPendingInputWithItsFeaturesAndBody()
        {
            var description =
                FoldSql.FoldMigrations((7, "WithBlock", ["""CREATE TABLE "T" ("a" int)""", CommentBlock]));

            description.Relation("T").Comment.Should().BeNull("the fold does not interpret DO blocks itself");

            var block = description.PendingDoBlocks.Should().ContainSingle().Subject;

            block.MigrationVersion.Should().Be(7);
            block.MigrationName.Should().Be("WithBlock");
            block.RecordedOrdinal.Should().Be(2);
            block.PositionInRecordedText.Should().Be(1);
            block.Features.Should().HaveFlag(DoBlockFeatures.Comment).And.HaveFlag(DoBlockFeatures.DynamicExecute);
            block.Body.Should().Contain("from a block");
            description.Unhandled.Should().BeEmpty();
        }

        [Fact]
        public void ABlockThatChangesTheSchemaLeavesLaterStatementsOnItsObjectsUnhandledNotSilent()
        {
            var description = FoldSql.FoldMigrations((7, "Renames", ["""CREATE TABLE "T" ("a" int)""", RenameBlock]),
                (8, "After", ["""ALTER TABLE "U" ADD COLUMN "b" int"""]));

            description.PendingDoBlocks.Single().Features.Should().HaveFlag(DoBlockFeatures.Alter);
            description.Unhandled.Should().ContainSingle().Which.Should().Match<UnhandledStatement>(u =>
                u.MigrationVersion == 8 && u.Kind == UnhandledKind.UnknownRelation && u.Detail == "public.U");
        }

        [Fact]
        public void StatementsDerivedFromABlockCanBeAppliedToTheSameFoldAtTheBlocksPlace()
        {
            var fold = new Jube.Schema.Fold.SchemaFold();

            fold.Apply(new FoldStatement(7, "Renames", 1, """CREATE TABLE "T" ("a" int)"""));
            fold.Apply(new FoldStatement(7, "Renames", 2, RenameBlock));
            fold.Apply(new FoldStatement(7, "Renames", 2, """ALTER TABLE "T" RENAME TO "U" """));
            fold.Apply(new FoldStatement(8, "After", 1, """ALTER TABLE "U" ADD COLUMN "b" int"""));

            var description = fold.Describe();

            description.Relation("U").ColumnNames().Should().Equal("a", "b");
            description.Unhandled.Should().BeEmpty();
            description.PendingDoBlocks.Should().ContainSingle();
        }
    }
}