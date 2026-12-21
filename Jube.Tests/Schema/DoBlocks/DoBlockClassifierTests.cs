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
using Jube.Schema.DoBlocks;
using Jube.Schema.DoBlocks.Models;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    public sealed class DoBlockClassifierTests
    {
        [Fact]
        public void ABlockOfInsertsUpdatesAndDeletesIsDataOnly()
        {
            DoBlockClassifier.Classify("""
                                       DECLARE v integer;
                                       BEGIN
                                           INSERT INTO "T" ("A") VALUES (1) RETURNING "Id" INTO v;
                                           UPDATE "T" SET "A" = 2;
                                           DELETE FROM "T" WHERE "A" = 3;
                                       END
                                       """).Should().Be(DoBlockShape.DataOnly);
        }

        [Fact]
        public void ADdlKeywordInsideAStringOfADataStatementDoesNotMakeABlockSchemaWork()
        {
            DoBlockClassifier.Classify("""
                                       BEGIN
                                           INSERT INTO "Note" ("Text") VALUES ('ALTER TABLE "X" DROP COLUMN "Y"; COMMENT ON TABLE "X" IS ''z''');
                                       END
                                       """).Should().Be(DoBlockShape.DataOnly);
        }

        [Fact]
        public void ALiteralDataStatementExecutedDynamicallyIsStillDataOnly()
        {
            DoBlockClassifier.Classify("""BEGIN EXECUTE 'UPDATE "T" SET "A" = 1 WHERE "B" = ''x'''; END""")
                .Should().Be(DoBlockShape.DataOnly);
        }

        [Fact]
        public void SelectsPerformRaiseDiagnosticsLoopsAndAssignmentsAreDataOnly()
        {
            DoBlockClassifier.Classify("""
                                       DECLARE v integer; n integer;
                                       BEGIN
                                           SELECT count(*) INTO v FROM "T";
                                           PERFORM pg_temp.helper();
                                           FOR i IN 1..3 LOOP
                                               n := i;
                                               UPDATE "T" SET "A" = n;
                                           END LOOP;
                                           GET DIAGNOSTICS n = ROW_COUNT;
                                           RAISE NOTICE 'done %', n;
                                           IF v > 1 THEN RETURN; END IF;
                                       END
                                       """).Should().Be(DoBlockShape.DataOnly);
        }

        [Fact]
        public void ABlockWhoseOnlySchemaStatementsAreOnItsOwnTemporaryTablesIsTemporaryObjectsOnly()
        {
            DoBlockClassifier.Classify("""
                                       BEGIN
                                           CREATE TEMP TABLE scratch (a int) ON COMMIT DROP;
                                           CREATE TEMPORARY TABLE other_scratch ON COMMIT DROP AS SELECT 1 AS a;
                                           ALTER TABLE scratch ADD COLUMN b int;
                                           CREATE INDEX ON scratch (a);
                                           INSERT INTO scratch VALUES (1, 2);
                                           DROP TABLE scratch;
                                       END
                                       """).Should().Be(DoBlockShape.TemporaryObjectsOnly);
        }

        [Fact]
        public void AlteringATableThatTheBlockDidNotCreateTemporaryNeedsInterpretation()
        {
            DoBlockClassifier.Classify("""BEGIN ALTER TABLE "Real" ADD COLUMN b int; END""")
                .Should().Be(DoBlockShape.NeedsInterpretation);

            DoBlockClassifier.Reason("""BEGIN ALTER TABLE "Real" ADD COLUMN b int; END""").Should()
                .Contain("ALTER TABLE");
        }

        [Fact]
        public void ATableOfTheSameNameInAnExplicitSchemaIsNotTheTemporaryTable()
        {
            DoBlockClassifier.Classify("""
                                       BEGIN
                                           CREATE TEMP TABLE scratch (a int);
                                           ALTER TABLE public.scratch ADD COLUMN b int;
                                       END
                                       """).Should().Be(DoBlockShape.NeedsInterpretation);
        }

        [Fact]
        public void ACommentOrACreateOrADropOfARealObjectNeedsInterpretation()
        {
            DoBlockClassifier.Classify("""BEGIN COMMENT ON TABLE "T" IS 'x'; END""").Should()
                .Be(DoBlockShape.NeedsInterpretation);
            DoBlockClassifier.Classify("""BEGIN CREATE INDEX "I" ON "T" ("A"); END""").Should()
                .Be(DoBlockShape.NeedsInterpretation);
            DoBlockClassifier.Classify("""BEGIN DROP INDEX "I"; END""").Should().Be(DoBlockShape.NeedsInterpretation);
        }

        [Fact]
        public void ADynamicStatementThatIsNotALiteralDataStatementNeedsInterpretation()
        {
            DoBlockClassifier.Classify("BEGIN EXECUTE format('COMMENT ON TABLE %I IS %L', 'T', 'x'); END")
                .Should().Be(DoBlockShape.NeedsInterpretation);

            DoBlockClassifier.Classify("""BEGIN EXECUTE 'ALTER TABLE "T" ADD COLUMN "A" int'; END""")
                .Should().Be(DoBlockShape.NeedsInterpretation);
        }

        [Fact]
        public void ASchemaStatementDeepInsideAnIfOrALoopStillNeedsInterpretation()
        {
            DoBlockClassifier.Classify("""
                                       DECLARE r record;
                                       BEGIN
                                           FOR r IN SELECT 1 LOOP
                                               IF true THEN
                                                   EXECUTE format('DROP TABLE %I', 'T');
                                               END IF;
                                           END LOOP;
                                       END
                                       """).Should().Be(DoBlockShape.NeedsInterpretation);
        }

        [Fact]
        public void ABlockThatDoesNotParseNeedsInterpretationSoItCanBeReported()
        {
            DoBlockClassifier.Classify("NOT PLPGSQL").Should().Be(DoBlockShape.NeedsInterpretation);
        }

        [Fact]
        public void ADataBlockHasNoReason()
        {
            DoBlockClassifier.Reason("BEGIN UPDATE \"T\" SET \"A\" = 1; END").Should().BeNull();
        }
    }
}