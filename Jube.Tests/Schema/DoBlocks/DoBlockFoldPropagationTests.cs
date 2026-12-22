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
using Jube.Schema.DoBlocks.Models;
using Jube.Schema.Fold.Models;
using Jube.Test.Schema.Fold;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class DoBlockFoldPropagationTests
    {
        private static readonly string[] model =
        [
            """CREATE TABLE "OldThing" ("Id" integer NOT NULL, "OldThingKey" text, "Name" text, CONSTRAINT "PK_OldThing" PRIMARY KEY ("Id"), CONSTRAINT "UQ_OldThing_Key" UNIQUE ("OldThingKey"))""",
            """CREATE INDEX "IX_OldThing_Key_Lower" ON "OldThing" (lower("OldThingKey")) WHERE "Name" IS NOT NULL""",
            """CREATE TABLE "OldThingVersion" ("Id" integer NOT NULL, "OldThingId" integer NOT NULL, CONSTRAINT "FK_OldThingVersion_OldThing" FOREIGN KEY ("OldThingId") REFERENCES "OldThing" ("Id"))""",
            """COMMENT ON TABLE "OldThing" IS 'The OldThing table, the old thing.'""",
            """COMMENT ON COLUMN "OldThing"."OldThingKey" IS 'Key of the OldThing.'"""
        ];

        private const string PatternRename = """
                                             DECLARE
                                                 r record;
                                                 pattern text := 'OldThing';
                                                 replacement text := 'NewThing';
                                             BEGIN
                                                 FOR r IN SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                                                          WHERE n.nspname = 'public' AND c.relkind = 'r' AND c.relname ~ pattern LOOP
                                                     EXECUTE format('ALTER TABLE public.%I RENAME TO %I', r.relname,
                                                         regexp_replace(r.relname, pattern, replacement, 'g'));
                                                 END LOOP;

                                                 FOR r IN SELECT c.relname AS table_name, a.attname AS column_name
                                                          FROM pg_attribute a JOIN pg_class c ON c.oid = a.attrelid JOIN pg_namespace n ON n.oid = c.relnamespace
                                                          WHERE n.nspname = 'public' AND c.relkind = 'r' AND a.attnum > 0 AND NOT a.attisdropped AND a.attname ~ pattern LOOP
                                                     EXECUTE format('ALTER TABLE public.%I RENAME COLUMN %I TO %I', r.table_name, r.column_name,
                                                         regexp_replace(r.column_name, pattern, replacement, 'g'));
                                                 END LOOP;

                                                 FOR r IN SELECT c.relname AS table_name, k.conname FROM pg_constraint k
                                                          JOIN pg_class c ON c.oid = k.conrelid JOIN pg_namespace n ON n.oid = c.relnamespace
                                                          WHERE n.nspname = 'public' AND k.conname ~ pattern LOOP
                                                     EXECUTE format('ALTER TABLE public.%I RENAME CONSTRAINT %I TO %I', r.table_name, r.conname,
                                                         regexp_replace(r.conname, pattern, replacement, 'g'));
                                                 END LOOP;

                                                 FOR r IN SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                                                          WHERE n.nspname = 'public' AND c.relkind = 'i' AND c.relname ~ pattern LOOP
                                                     EXECUTE format('ALTER INDEX public.%I RENAME TO %I', r.relname, regexp_replace(r.relname, pattern, replacement, 'g'));
                                                 END LOOP;

                                                 FOR r IN SELECT c.relname AS table_name, d.description FROM pg_description d
                                                          JOIN pg_class c ON c.oid = d.objoid AND d.objsubid = 0 JOIN pg_namespace n ON n.oid = c.relnamespace
                                                          WHERE n.nspname = 'public' AND c.relkind = 'r' AND d.description ~ pattern LOOP
                                                     EXECUTE format('COMMENT ON TABLE public.%I IS %L', r.table_name, regexp_replace(r.description, pattern, replacement, 'g'));
                                                 END LOOP;

                                                 FOR r IN SELECT c.relname AS table_name, a.attname AS column_name, d.description FROM pg_description d
                                                          JOIN pg_class c ON c.oid = d.objoid AND d.objsubid > 0
                                                          JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum = d.objsubid
                                                          JOIN pg_namespace n ON n.oid = c.relnamespace
                                                          WHERE n.nspname = 'public' AND c.relkind = 'r' AND d.description ~ pattern LOOP
                                                     EXECUTE format('COMMENT ON COLUMN public.%I.%I IS %L', r.table_name, r.column_name,
                                                         regexp_replace(r.description, pattern, replacement, 'g'));
                                                 END LOOP;
                                             END
                                             """;

        private static SchemaDescription Folded(params string[] after)
        {
            return DoBlockHarness.Fold((1, model), (2, [DoBlockHarness.Do(PatternRename)]), (3, after));
        }

        [Fact]
        public void APatternRenameOfTablesColumnsConstraintsIndexesAndCommentsCarriesEveryObjectToItsNewName()
        {
            var description = Folded();

            description.Unhandled.Should().BeEmpty();
            description.Relations.Select(r => r.Name).Should().Equal("NewThing", "NewThingVersion");

            var table = description.Relation("NewThing");

            table.ColumnNames().Should().Equal("Id", "NewThingKey", "Name");
            table.Constraints.Select(c => c.Name).Should().BeEquivalentTo("PK_NewThing", "UQ_NewThing_Key");
            table.Comment.Should().Be("The NewThing table, the new thing.".Replace("the new thing", "the old thing"));
            table.Column("NewThingKey").Comment.Should().Be("Key of the NewThing.");
        }

        [Fact]
        public void ARenamedColumnIsFollowedByTheIndexExpressionAndTheConstraintColumnsThatUsedIt()
        {
            var table = Folded().Relation("NewThing");

            table.Constraints.Single(c => c.Name == "UQ_NewThing_Key").Columns.Should().Equal("NewThingKey");

            var index = table.Indexes.Single(i => i.Name == "IX_NewThing_Key_Lower");

            index.Keys.Single().Expression.Should().Contain("NewThingKey").And.NotContain("OldThingKey");
            index.ReferencedColumns.Should().Contain("NewThingKey").And.NotContain("OldThingKey");
        }

        [Fact]
        public void ARenamedTableIsFollowedByTheForeignKeyThatReferencesIt()
        {
            var key = Folded().Relation("NewThingVersion").Constraints.Single(c => c.Kind == ConstraintKind.ForeignKey);

            key.ReferencedTable.Should().Be("NewThing");
            key.Columns.Should().Equal("NewThingId");
            key.Name.Should().Be("FK_NewThingVersion_NewThing");
        }

        [Fact]
        public void ALaterStatementOnTheRenamedTableAppliesAtItsPlaceInHistory()
        {
            var description = Folded("""ALTER TABLE "NewThing" ADD COLUMN "Extra" integer""",
                """CREATE INDEX "IX_NewThing_Extra" ON "NewThing" ("Extra")""",
                """COMMENT ON COLUMN "NewThing"."Extra" IS 'Added after the rename.'""");

            description.Unhandled.Should().BeEmpty();

            var table = description.Relation("NewThing");

            table.ColumnNames().Should().Equal("Id", "NewThingKey", "Name", "Extra");
            table.Indexes.Select(i => i.Name).Should().Contain("IX_NewThing_Extra");
            table.Column("Extra").Comment.Should().Be("Added after the rename.");
        }

        [Fact]
        public void AStatementOnTheOldNameAfterTheRenameIsAnUnhandledStatementNotSilentlyAccepted()
        {
            var description = Folded("""ALTER TABLE "OldThing" ADD COLUMN "Extra" integer""");

            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnknownRelation);
        }

        [Fact]
        public void TheBlocksEffectIsRecordedAsEvaluatedWithItsTemplateAndTheNumberOfStatementsItRan()
        {
            var resolution = Folded().DoBlocks.Should().ContainSingle().Subject;

            resolution.Disposition.Should().Be(DoBlockDisposition.Evaluated);
            resolution.Template.Should().Be(DoBlockTemplate.CatalogueLoop);
            resolution.MigrationVersion.Should().Be(2);
            resolution.StatementsExecuted.Should().BeGreaterThan(8);
        }

        [Fact]
        public void TheNestedStatementsAreCountedApartFromTheRecordedOnesSoTheRecordedTotalStaysExact()
        {
            var description = Folded();

            var counts = description.Counts.ToDictionary(c => c.Name, c => c.Count);

            counts.Where(c => c.Key.StartsWith("Statements:")).Sum(c => c.Value).Should().Be(model.Length + 1);
            counts.Where(c => c.Key.StartsWith("DoBlockStatements:")).Sum(c => c.Value).Should().BeGreaterThan(8);
        }

        [Fact]
        public void ARenameLoopThatFindsNothingToRenameChangesNothing()
        {
            var description = DoBlockHarness.Fold((1, model),
                (2, [DoBlockHarness.Do(PatternRename.Replace("'OldThing'", "'Nothing'"))]));

            description.Relations.Select(r => r.Name).Should().Equal("OldThing", "OldThingVersion");
            description.DoBlocks.Single().Disposition.Should().Be(DoBlockDisposition.Evaluated);
        }

        [Fact]
        public void AGuardedRenameRunsOnlyWhileTheOldNameExistsSoRunningTheSameBlockTwiceIsHarmless()
        {
            const string guarded = """
                                   BEGIN
                                       IF to_regclass('public."OldThing"') IS NOT NULL AND to_regclass('public."NewThing"') IS NULL THEN
                                           ALTER TABLE "OldThing" RENAME TO "NewThing";
                                       END IF;
                                   END
                                   """;

            var description = DoBlockHarness.Fold((1, model), (2, [DoBlockHarness.Do(guarded)]),
                (3, [DoBlockHarness.Do(guarded)]));

            description.Unhandled.Should().BeEmpty();
            description.Relations.Select(r => r.Name).Should().Contain("NewThing").And.NotContain("OldThing");
        }

        [Fact]
        public void ABlockThatCannotBeEvaluatedLeavesTheFoldUnchangedAndIsRecordedAsPendingAndUnhandled()
        {
            const string body = """
                                BEGIN
                                    ALTER TABLE "OldThing" ADD COLUMN "Half" integer;
                                    EXECUTE format('%s', now());
                                END
                                """;

            var description = DoBlockHarness.Fold((1, model), (2, [DoBlockHarness.Do(body)]));

            description.Relation("OldThing").ColumnNames().Should().Equal("Id", "OldThingKey", "Name");
            description.PendingDoBlocks.Should().ContainSingle();
            description.Unhandled.Should().ContainSingle().Which.Kind.Should().Be(UnhandledKind.UnsupportedConstruct);
            description.DoBlocks.Single().Disposition.Should().Be(DoBlockDisposition.NotEvaluable);
            description.DoBlocks.Single().Reason.Should().Contain("now");
        }

        [Fact]
        public void AStatementTheBlockExecutesThatTheFoldCannotApplyIsKeptAsUnhandled()
        {
            var description = DoBlockHarness.Fold((1, model),
                (2, [DoBlockHarness.Do("""BEGIN ALTER TABLE "Missing" ADD COLUMN "A" int; END""")]));

            description.Unhandled.Should().ContainSingle().Which.Detail.Should().Be("public.Missing");
            description.DoBlocks.Single().Disposition.Should().Be(DoBlockDisposition.Evaluated);
        }

        [Fact]
        public void ATemporaryTableTheBlockCreatesHasNoEffectAndDoesNotLeakIntoTheNextMigration()
        {
            const string body = """
                                BEGIN
                                    CREATE TEMP TABLE scratch (a int) ON COMMIT DROP;
                                    ALTER TABLE scratch ADD COLUMN b int;
                                    INSERT INTO scratch VALUES (1, 2);
                                END
                                """;

            var description = DoBlockHarness.Fold((1, model), (2, [DoBlockHarness.Do(body)]),
                (3, ["""CREATE TABLE scratch ("a" integer)"""]));

            description.Relations.Select(r => r.Name).Should().Contain("scratch");
            description.DoBlocks.First().Disposition.Should().Be(DoBlockDisposition.TemporaryObjectsOnly);
            description.Unhandled.Should().BeEmpty();
        }

        [Fact]
        public void ADeclaredExclusionLeavesTheFoldAloneAndSaysWhy()
        {
            var exclusion = new DoBlockExclusion(2, 1, 1, DoBlockExclusionReason.DateDependentPartitions, "Because.",
                "OldThing");

            var description = DoBlockHarness.FoldWith([exclusion], (1, model),
                (2, [DoBlockHarness.Do("BEGIN EXECUTE format('CREATE TABLE %I (a int)', 'x' || now()); END")]));

            var resolution = description.DoBlocks.Single();

            resolution.Disposition.Should().Be(DoBlockDisposition.Excluded);
            resolution.Reason.Should().Be("Because.");
            description.Relations.Should().HaveCount(2);
            description.Unhandled.Should().BeEmpty();
            description.PendingDoBlocks.Should().BeEmpty();
        }

        [Fact]
        public void ADataOnlyBlockIsPositivelyClassifiedAndTheFoldIsUntouched()
        {
            var description = DoBlockHarness.Fold((1, model),
                (2, [DoBlockHarness.Do("""BEGIN UPDATE "OldThing" SET "Name" = 'x'; DELETE FROM "OldThing"; END""")]));

            description.DoBlocks.Single().Disposition.Should().Be(DoBlockDisposition.DataOnly);
            description.Relations.Should().HaveCount(2);
        }

        [Fact]
        public void TwoFoldsOfTheSameBlocksAreIdenticalInEveryResolutionAndInTheDescription()
        {
            var first = Folded();
            var second = Folded();

            second.DoBlocks.Should().Equal(first.DoBlocks);

            Jube.Schema.Fold.Serialisation.CanonicalSchemaSerialiser.Serialise(second).Should()
                .Be(Jube.Schema.Fold.Serialisation.CanonicalSchemaSerialiser.Serialise(first));
        }

        [Fact]
        public void TheFoldWithoutAnInterpreterStillLeavesTheBlockPendingAsBefore()
        {
            var fold = new Jube.Schema.Fold.SchemaFold();

            fold.Apply(new FoldStatement(1, "A", 1, model[0]));
            fold.Apply(new FoldStatement(2, "B", 1, DoBlockHarness.Do(PatternRename)));

            var description = fold.Describe();

            description.PendingDoBlocks.Should().ContainSingle();
            description.DoBlocks.Should().BeEmpty();
            description.Relations.Single().Name.Should().Be("OldThing");
        }
    }
}