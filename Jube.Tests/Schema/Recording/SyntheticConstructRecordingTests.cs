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
using Jube.Schema.Recording.Models;
using Jube.Schema.Statements.Models;
using Jube.Test.Schema.Recording.Synthetic;
using Xunit;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Unit")]
    public sealed class SyntheticConstructRecordingTests(SyntheticRecordingFixture fx)
        : IClassFixture<SyntheticRecordingFixture>
    {
        [Fact]
        public void EverySyntheticMigrationIsRecordedOnceInVersionOrder()
        {
            fx.Recorded.Should().HaveCount(18);
            fx.Recorded.Select(r => r.Version).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        }

        [Fact]
        public void CreateTableAndForeignKeyAreRenderedByTheFluentMigratorPostgresGenerator()
        {
            var recorded = fx.Get<SyntheticCreateTable>();

            recorded.Status.Should().Be(RecordingStatus.Full);
            recorded.Statements.Select(s => s.Origin).Should().OnlyContain(o => o == StatementOrigin.FluentExpression);

            recorded.Statements[0].Text.Should().Be(
                "CREATE TABLE \"public\".\"SyntheticParent\" (\"Id\" integer NOT NULL GENERATED ALWAYS AS IDENTITY, \"Name\" varchar(64) NOT NULL, \"Active\" smallint NOT NULL DEFAULT 1, \"CreatedDate\" timestamp, CONSTRAINT \"PK_SyntheticParent\" PRIMARY KEY (\"Id\"));");

            recorded.Statements[2].Text.Should().Be(
                "ALTER TABLE \"public\".\"SyntheticChild\" ADD CONSTRAINT \"FK_SyntheticChild_SyntheticParentId_SyntheticParent_Id\" FOREIGN KEY (\"SyntheticParentId\") REFERENCES \"public\".\"SyntheticParent\" (\"Id\");");

            fx.ParsedFor<SyntheticCreateTable>().Select(s => s.Kind).Should()
                .Equal(StatementKind.CreateTable, StatementKind.CreateTable, StatementKind.AlterTable);
        }

        [Fact]
        public void AlterAddDropRenameAndDeleteAreRecordedInOrderWithoutEmptyStatements()
        {
            var recorded = fx.Get<SyntheticAlterTable>();

            recorded.Statements.Select(s => s.Text).Should().Equal(
                "ALTER TABLE \"public\".\"SyntheticParent\" ADD \"Extra\" integer;",
                "ALTER TABLE \"public\".\"SyntheticParent\" DROP COLUMN \"CreatedDate\";",
                "ALTER TABLE \"public\".\"SyntheticParent\" RENAME COLUMN \"Name\" TO \"Title\";",
                "ALTER TABLE \"public\".\"SyntheticChild\" RENAME TO \"SyntheticChildRenamed\";",
                "DROP TABLE \"public\".\"SyntheticChildRenamed\";");

            fx.ParsedFor<SyntheticAlterTable>().SelectMany(s => s.AlterTableCommands).Should()
                .Equal(AlterTableCommandKind.AddColumn, AlterTableCommandKind.DropColumn);

            fx.ParsedFor<SyntheticAlterTable>().Select(s => s.Kind).Should().Equal(StatementKind.AlterTable,
                StatementKind.AlterTable, StatementKind.Rename, StatementKind.Rename, StatementKind.DropTable);
        }

        [Fact]
        public void PlainUniquePartialAndExpressionIndexesAreAllRecorded()
        {
            var recorded = fx.Get<SyntheticIndexes>();

            recorded.Statements.Select(s => s.Text).Should().Equal(
                "CREATE INDEX \"IX_SyntheticParent_Title\" ON \"public\".\"SyntheticParent\" (\"Title\" ASC);",
                "CREATE UNIQUE INDEX \"UX_SyntheticParent_Title\" ON \"public\".\"SyntheticParent\" (\"Title\" ASC);",
                "CREATE UNIQUE INDEX IF NOT EXISTS \"UX_SyntheticParent_Partial\" ON \"SyntheticParent\" (\"Title\") WHERE \"Active\" = 1;",
                "CREATE INDEX IF NOT EXISTS \"IX_SyntheticParent_Expression\" ON \"SyntheticParent\" (lower(\"Title\"));");

            recorded.Statements.Select(s => s.Origin).Should().Equal(StatementOrigin.FluentExpression,
                StatementOrigin.FluentExpression, StatementOrigin.ExecuteSql, StatementOrigin.ExecuteSql);

            fx.ParsedFor<SyntheticIndexes>().Select(s => s.Kind).Should()
                .OnlyContain(k => k == StatementKind.CreateIndex);
        }

        [Fact]
        public void LiteralCommentsOnATableAndAColumnAreRecordedAndClassified()
        {
            fx.Get<SyntheticComments>().Statements.Select(s => s.Origin).Should()
                .OnlyContain(o => o == StatementOrigin.ExecuteSql);

            fx.ParsedFor<SyntheticComments>().Select(s => s.Kind).Should()
                .Equal(StatementKind.CommentOnTable, StatementKind.CommentOnColumn);
        }

        [Fact]
        public void ALiteralExecuteSqlTextWithTwoStatementsIsOneRecordedTextAndTwoParsedStatements()
        {
            fx.Get<SyntheticExecuteSql>().Statements.Should().ContainSingle();

            fx.ParsedFor<SyntheticExecuteSql>().Select(s => s.Kind).Should()
                .Equal(StatementKind.AlterTable, StatementKind.Update);
        }

        [Fact]
        public void AnEmbeddedScriptIsRecordedWithItsOrigin()
        {
            var recorded = fx.Get<SyntheticEmbeddedScript>();

            recorded.Status.Should().Be(RecordingStatus.Full);
            recorded.Statements.Should().ContainSingle().Which.Origin.Should().Be(StatementOrigin.EmbeddedScript);
            recorded.Statements[0].Text.Should().Contain("CREATE TABLE \"SyntheticFromScript\"");
        }

        [Fact]
        public void AScriptFileIsRecordedWithItsOrigin()
        {
            var recorded = fx.Get<SyntheticScriptFile>();

            recorded.Status.Should().Be(RecordingStatus.Full);
            recorded.Statements.Should().ContainSingle().Which.Origin.Should().Be(StatementOrigin.ExecuteScript);
            recorded.Statements[0].Text.Should().Contain("CREATE TABLE \"SyntheticFromFile\"");
        }

        [Fact]
        public void AConnectionDelegateIsClassifiedNeverInvokedAndTheStatementsAroundItAreKept()
        {
            var recorded = fx.Get<SyntheticWithConnection>();

            recorded.Status.Should().Be(RecordingStatus.Partial);
            recorded.Limitations.Should().ContainSingle().Which.Kind.Should()
                .Be(RecordingLimitationKind.WithConnectionDelegate);
            recorded.Limitations[0].Detail.Should().Contain(nameof(SyntheticWithConnection));
            recorded.Statements.Select(s => s.Text).Should().Equal(
                "CREATE TABLE \"public\".\"SyntheticBeforeConnection\" (\"Id\" integer NOT NULL);",
                "CREATE TABLE \"public\".\"SyntheticAfterConnection\" (\"Id\" integer NOT NULL);");

            SyntheticWithConnection.Invocations.Should().Be(0);
        }

        [Fact]
        public void AnIfDatabaseBranchIsDecidedStaticallyForPostgresAndTheOtherBranchIsNotRecorded()
        {
            var recorded = fx.Get<SyntheticIfDatabase>();

            recorded.Status.Should().Be(RecordingStatus.Full);
            recorded.Statements.Select(s => s.Text).Should().Equal("SELECT 'postgres branch'");
        }

        [Fact]
        public void ASchemaQueryIsClassifiedAndTheStatementsBeforeItAreKept()
        {
            var recorded = fx.Get<SyntheticSchemaQuery>();

            recorded.Status.Should().Be(RecordingStatus.Partial);
            recorded.Limitations.Should().ContainSingle().Which.Should()
                .Be(new RecordingLimitation(RecordingLimitationKind.SchemaQuery, "TableExists"));
            recorded.Statements.Should().ContainSingle().Which.Text.Should().Contain("SyntheticBeforeQuery");
        }

        [Fact]
        public void AnExceptionInUpIsClassifiedWithItsTypeAndTheStatementsBeforeItAreKept()
        {
            var recorded = fx.Get<SyntheticThrows>();

            recorded.Status.Should().Be(RecordingStatus.Partial);
            recorded.Limitations.Should().ContainSingle().Which.Kind.Should()
                .Be(RecordingLimitationKind.ThrewDuringRecording);
            recorded.Limitations[0].Detail.Should().Be("InvalidOperationException: synthetic failure");
            recorded.Statements.Should().ContainSingle();
        }

        [Fact]
        public void ARealCacheServiceIsNeverAvailableSoRedisWorkIsClassifiedAsAFailureNotPerformed()
        {
            var recorded = fx.Get<SyntheticCacheService>();

            recorded.Status.Should().Be(RecordingStatus.Partial);
            recorded.Limitations.Should().ContainSingle().Which.Detail.Should().StartWith("NullReferenceException");
            recorded.Observations.Should().Contain(o => o.Kind == RecordingObservationKind.UsesCacheService);
        }

        [Fact]
        public void AnInvalidExpressionIsClassifiedAsAValidationFailure()
        {
            var recorded = fx.Get<SyntheticInvalid>();

            recorded.Limitations.Should().Contain(l => l.Kind == RecordingLimitationKind.ValidationFailed);
            recorded.Status.Should().NotBe(RecordingStatus.Full);
        }

        [Fact]
        public void TheStubEnvironmentOffersOnlyAFixedPasswordHashingKeyAndNoConnectionString()
        {
            var recorded = fx.Get<SyntheticEnvironment>();

            recorded.Statements.Should().ContainSingle().Which.Text.Should().Be("SELECT 'True', 'none'");
            recorded.Observations.Should().ContainSingle().Which.Kind.Should()
                .Be(RecordingObservationKind.UsesEnvironmentSettings);
        }

        [Fact]
        public void ATransactionlessMigrationIsObservedAndItsConcurrentIndexIsRecorded()
        {
            var recorded = fx.Get<SyntheticOutsideTransaction>();

            recorded.TransactionBehavior.Should().Be(FluentMigrator.TransactionBehavior.None);
            recorded.Observations.Should().Contain(o => o.Kind == RecordingObservationKind.RunsOutsideTransaction);
            recorded.Statements.Should().ContainSingle().Which.Text.Should().Contain("CREATE INDEX CONCURRENTLY");
        }

        [Fact]
        public void AGeneratedValueMakesOnlyThatStatementVolatile()
        {
            var recorded = fx.Get<SyntheticVolatile>();

            recorded.Statements.Select(s => s.IsVolatile).Should().Equal(false, true);
            recorded.Observations.Should().Contain(o => o.Kind == RecordingObservationKind.VolatileStatements);
            recorded.Statements[0].StableText.Should().Be(recorded.Statements[0].Text);
        }

        [Fact]
        public void ADoBlockIsParsedAsOneOpaqueStatementAndItsBodyIsClassified()
        {
            var parsed = fx.ParsedFor<SyntheticDoBlocks>();

            parsed.Should().OnlyContain(s => s.Kind == StatementKind.DoBlock);

            parsed.Select(s => s.DoBlock!.BodyKind).Should().Equal(DoBlockBodyKind.DynamicDdl,
                DoBlockBodyKind.LoopedDynamicDdl, DoBlockBodyKind.LiteralDdl, DoBlockBodyKind.DataWork,
                DoBlockBodyKind.Other);
        }

        [Fact]
        public void AGuardedDynamicCommentIsCountedAsOneCommentOutsideAnyLoop()
        {
            var analysis = fx.ParsedFor<SyntheticDoBlocks>()[0].DoBlock!;

            analysis.Features.Should().HaveFlag(DoBlockFeatures.Comment)
                .And.HaveFlag(DoBlockFeatures.CatalogueGuard)
                .And.HaveFlag(DoBlockFeatures.DynamicExecute);

            analysis.Features.Should().NotHaveFlag(DoBlockFeatures.Loop);
            analysis.CommentStatementCount.Should().Be(1);
            analysis.CommentStatementsInLoops.Should().Be(0);
            analysis.DynamicStatementCount.Should().Be(1);
        }

        [Fact]
        public void ALoopOverTheCatalogueThatCommentsIsFlaggedAsALoopWhoseCommentsCannotBeCountedStatically()
        {
            var analysis = fx.ParsedFor<SyntheticDoBlocks>()[1].DoBlock!;

            analysis.Features.Should().HaveFlag(DoBlockFeatures.Loop).And.HaveFlag(DoBlockFeatures.CatalogueLoop);
            analysis.CommentStatementCount.Should().Be(1);
            analysis.CommentStatementsInLoops.Should().Be(1);
        }

        [Fact]
        public void ALiteralDdlBodyIsNeitherDynamicNorLooped()
        {
            var analysis = fx.ParsedFor<SyntheticDoBlocks>()[2].DoBlock!;

            analysis.Features.Should().HaveFlag(DoBlockFeatures.Alter);
            analysis.Features.Should().NotHaveFlag(DoBlockFeatures.DynamicExecute);
            analysis.DynamicStatementCount.Should().Be(0);
        }

        [Fact]
        public void ADataBodyAndARaiseOnlyBodyCarryNoSchemaDdl()
        {
            var parsed = fx.ParsedFor<SyntheticDoBlocks>();

            parsed[3].DoBlock!.Features.Should().Be(DoBlockFeatures.Dml);
            parsed[4].DoBlock!.Features.Should().Be(DoBlockFeatures.Raise);
        }

        [Fact]
        public void ATextThatDoesNotParseIsReportedByMigrationAndNeverDropped()
        {
            var failure = fx.Parsed.Failures.Where(f => f.MigrationName == nameof(SyntheticUnparseable)).Should()
                .ContainSingle().Subject;

            failure.MigrationName.Should().Be(nameof(SyntheticUnparseable));
            failure.RecordedOrdinal.Should().Be(1);
            failure.TextStart.Should().StartWith("CREATE TABEL");
            failure.Message.Should().NotBeNullOrWhiteSpace();
        }

        [Fact]
        public void ARecordedStatementTextIsNeverEmpty()
        {
            fx.Recorded.SelectMany(r => r.Statements).Should().OnlyContain(s => !string.IsNullOrWhiteSpace(s.Text));
        }
    }
}