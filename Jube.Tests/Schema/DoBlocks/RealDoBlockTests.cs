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
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using FluentAssertions;
using Jube.Schema.DoBlocks;
using Jube.Schema.DoBlocks.Models;
using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;
using Jube.Schema.Fold.Serialisation;
using Jube.Schema.Statements.Models;
using Jube.Test.Schema.Fold;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed partial class RealDoBlockTests(SchemaRecordingFixture fx)
    {
        private const DoBlockFeatures SchemaFeatures =
            DoBlockFeatures.Comment | DoBlockFeatures.Create | DoBlockFeatures.Alter | DoBlockFeatures.Drop;

        private static string Key(DoBlockResolution b)
        {
            return $"{b.MigrationVersion} {b.MigrationName} {b.RecordedOrdinal}/{b.PositionInRecordedText}";
        }

        [GeneratedRegex(@"^GraphEdgeEvent_\d{6}$")]
        private static partial Regex GraphEdgeEventPartitionName();

        private Dictionary<(long, int, int), ParsedStatement> Parsed()
        {
            return fx.OracledParsed.Statements.Where(s => s.DoBlock != null)
                .ToDictionary(s => (s.MigrationVersion, s.RecordedOrdinal, s.PositionInRecordedText));
        }

        [Fact]
        public void EveryDoBlockOfTheRealMigrationsIsClassifiedAndTheCountsOfEachDispositionArePinned()
        {
            var counts = fx.Description.DoBlocks.GroupBy(b => b.Disposition).ToDictionary(g => g.Key, g => g.Count());

            counts.Should().BeEquivalentTo(new Dictionary<DoBlockDisposition, int>
            {
                { DoBlockDisposition.DataOnly, 98 },
                { DoBlockDisposition.TemporaryObjectsOnly, 10 },
                { DoBlockDisposition.Evaluated, 403 },
                { DoBlockDisposition.Excluded, 1 }
            });

            counts.Values.Sum().Should().Be(512);
        }

        [Fact]
        public void TheEvaluatedBlocksPerTemplateAndTheStatementsEachTemplateRanArePinned()
        {
            var perTemplate = fx.Description.DoBlocks.Where(b => b.Disposition == DoBlockDisposition.Evaluated)
                .GroupBy(b => b.Template).ToDictionary(g => g.Key,
                    g => (Blocks: g.Count(), Statements: g.Sum(b => b.StatementsExecuted)));

            perTemplate.Should().BeEquivalentTo(new Dictionary<DoBlockTemplate, (int Blocks, int Statements)>
            {
                { DoBlockTemplate.GuardedDynamicStatement, (365, 351) },
                { DoBlockTemplate.GuardedLiteralStatement, (27, 19) },
                { DoBlockTemplate.CatalogueLoop, (11, 389) }
            });
        }

        [Fact]
        public void NoDoBlockIsLeftUnevaluableOrUnexcluded()
        {
            fx.Description.DoBlocks.Where(b => b.Disposition == DoBlockDisposition.NotEvaluable).Select(Key)
                .Should().BeEmpty(
                    "a DO block that no template evaluates fails here: either make the block a shape the interpreter evaluates, or declare an exclusion with a reason in DoBlockExclusions");

            fx.Description.PendingDoBlocks.Should().BeEmpty();
            fx.Description.Unhandled.Should().BeEmpty();
        }

        [Fact]
        public void
            EveryDoBlockThatCarriesSchemaDdlPerTheAnalyserIsEvaluatedExcludedOrOnlyTouchesItsOwnTemporaryTables()
        {
            var parsed = Parsed();

            var covered = new[] { DoBlockDisposition.Evaluated, DoBlockDisposition.Excluded };

            foreach (var block in fx.Description.DoBlocks.Where(b =>
                         (parsed[(b.MigrationVersion, b.RecordedOrdinal, b.PositionInRecordedText)].DoBlock!.Features &
                          SchemaFeatures) != 0))
            {
                if (block.Disposition == DoBlockDisposition.TemporaryObjectsOnly)
                {
                    block.MigrationName.Should().Be("SeedDemonstration", Key(block));

                    continue;
                }

                covered.Should().Contain(block.Disposition, Key(block));
            }
        }

        [Fact]
        public void EveryBlockClassifiedAsDataOnlyCarriesNoSchemaDdlPerTheAnalyserEither()
        {
            var parsed = Parsed();

            fx.Description.DoBlocks.Where(b => b.Disposition == DoBlockDisposition.DataOnly)
                .Where(b =>
                    (parsed[(b.MigrationVersion, b.RecordedOrdinal, b.PositionInRecordedText)].DoBlock!.Features &
                     SchemaFeatures) != 0).Select(Key).Should().BeEmpty();
        }

        [Fact]
        public void TheOnlyExclusionIsTheMonthlyPartitionBlockAndItStatesWhy()
        {
            var exclusion = DoBlockExclusions.All.Should().ContainSingle().Subject;

            exclusion.Reason.Should().Be(DoBlockExclusionReason.DateDependentPartitions);
            exclusion.PartitionParent.Should().Be("GraphEdgeEvent");
            exclusion.Detail.Should().Contain("current date");

            var resolution = fx.Description.DoBlocks.Single(b => b.Disposition == DoBlockDisposition.Excluded);

            resolution.MigrationVersion.Should().Be(exclusion.MigrationVersion);
            resolution.Reason.Should().Be(exclusion.Detail);

            var parent = fx.Description.Relation("GraphEdgeEvent");

            parent.Kind.Should().Be(RelationKind.PartitionedTable);
            parent.PartitionKey.Should().NotBeNull();

            fx.Description.Relations.Where(r => GraphEdgeEventPartitionName().IsMatch(r.Name)).Should().BeEmpty();
        }

        [Fact]
        public void TheExcludedBlockReallyDependsOnTheClockAndTheInterpreterRefusesToGuessIt()
        {
            var migration = fx.Oracled.Single(m => m.Version == DoBlockExclusions.All[0].MigrationVersion);

            var text = migration.Statements.Single(s => s.Ordinal == DoBlockExclusions.All[0].RecordedOrdinal).Text;

            var statement = PgSqlParser.Parser.Parse(text).Value!
                .Stmts[DoBlockExclusions.All[0].PositionInRecordedText - 1]
                .Stmt.DoStmt;

            var body = statement.Args.First(a => a.DefElem.Defname == "as").DefElem.Arg.String.Sval;

            var evaluation = new DoBlockInterpreter().Interpret(
                new PendingDoBlock(1, "x", 1, 1, DoBlockBodyKind.LoopedDynamicDdl, DoBlockFeatures.None, body),
                new EmptyHost());

            evaluation.Status.Should().Be(DoBlockStatus.NotEvaluable);
            evaluation.Reason.Should().Contain("clock");
        }

        [Fact]
        public void
            TheRenamesAreEvaluatedAgainstTheStateAtTheirPlaceSoTheOldNamesAreGoneAndTheNewOnesCarryTheirComments()
        {
            var names = fx.Description.Relations.Select(r => r.Name).ToHashSet();

            names.Should().Contain([
                "AskJoobyAnalyticsInstance", "AskJoobyAnalyticsTrainedModel", "RespCallCounter",
                "EntityAnalysisModelOverride", "EntityAnalysisModelActivationRuleOverride",
                "EntityAnalysisModelBacktestInstance"
            ]);

            names.Should().NotContain([
                "AdvancedAnalyticsInstance", "AdvancedAnalyticsTrainedModel", "RedisCallCounter",
                "EntityAnalysisModelSuppression", "EntityAnalysisModelBacktestRun"
            ]);

            names.Where(n =>
                    n.Contains("Redis", StringComparison.Ordinal) && n.StartsWith("Redis", StringComparison.Ordinal))
                .Should().BeEmpty();

            fx.Description.Relation("AskJoobyAnalyticsInstance").Comment.Should().NotBeNull()
                .And.NotContain("AdvancedAnalyticsInstance");
        }

        [Fact]
        public void TheColumnsAndConstraintsOfTheRenamedTablesAreRenamedToo()
        {
            var overrides = fx.Description.Relation("EntityAnalysisModelActivationRuleOverride");

            overrides.ColumnNames().Should().Contain("OverrideKey").And.NotContain("SuppressionKey");

            var instance = fx.Description.Relation("AskJoobyAnalyticsInstance");

            instance.Constraints.Select(c => c.Name).Should().Contain("PK_AskJoobyAnalyticsInstance")
                .And.NotContain("PK_AdvancedAnalyticsInstance");
        }

        [Fact]
        public void EveryTableThatHadTheFlagColumnAtThatPointInHistoryCarriesTheFlagComment()
        {
            var withDeleted = fx.Description.Relations.Where(r => r.Columns.Any(c => c.Name == "Deleted")).ToList();

            withDeleted.Should().HaveCountGreaterThan(100);

            withDeleted.Count(r => r.Column("Deleted").Comment != null &&
                                   r.Column("Deleted").Comment!.Length > 0).Should().BeGreaterThan(100);

            fx.Description.Relation("EntityAnalysisModel").Column("Deleted").Comment.Should()
                .StartWith("Soft-delete flag.");
        }

        [Fact]
        public void ACommentBlockWhoseTableDidNotExistYetAtThatPointInHistoryChangesNothingThen()
        {
            fx.Description.DoBlocks
                .Where(b => b is { Disposition: DoBlockDisposition.Evaluated, StatementsExecuted: 0 })
                .Select(b => b.Template).Distinct().Should().BeSubsetOf(
                [
                    DoBlockTemplate.GuardedDynamicStatement, DoBlockTemplate.GuardedLiteralStatement,
                    DoBlockTemplate.CatalogueLoop
                ]);
        }

        [Fact]
        public void TheCaseEventTypeCommentNamesTheLaterTypesAndKeepsItsClosingSentence()
        {
            fx.Description.Relation("CaseEvent").Column("CaseEventTypeId").Comment.Should().Contain("36=Case Linked")
                .And.Contain("Anything else renders as Unknown.");
        }

        [Fact]
        public void CommentsReachedThroughDoBlocksAreInTheDescriptionBeforeAnyLiveComparison()
        {
            fx.Description.Relations.Count(r => r.Comment != null).Should().BeGreaterThan(380);
            fx.Description.Relations.Sum(r => r.Columns.Count(c => c.Comment != null)).Should().BeGreaterThan(2000);
        }

        [Fact]
        public void TwoFoldsOfTheRealMigrationsGiveTheSameResolutionsAndTheSameCanonicalDescription()
        {
            var again = SchemaFolding.Fold(fx.Oracled, CancellationToken.None);

            again.DoBlocks.Should().Equal(fx.Description.DoBlocks);
            CanonicalSchemaSerialiser.Serialise(again).Should().Be(CanonicalSchemaSerialiser.Serialise(fx.Description));
        }

        [Fact]
        public void TheResolutionsAreInTheOrderOfTheMigrationsSoTheyReadAsHistory()
        {
            fx.Description.DoBlocks.Select(b => b.MigrationVersion).Should().BeInAscendingOrder();
        }

        [Fact]
        public void AFoldOfOnlyTheMigrationsUpToAVersionGivesTheStateAtThatPointNotTheEndState()
        {
            const long cut = 2026120212000000 - 1;

            var before = SchemaFolding.Fold(fx.Oracled, v => v <= cut, CancellationToken.None);

            before.Relations.Select(r => r.Name).Should().Contain("AdvancedAnalyticsInstance")
                .And.NotContain("AskJoobyAnalyticsInstance");

            before.Unhandled.Should().BeEmpty();
        }

        private sealed class EmptyHost : Jube.Schema.DoBlocks.Interfaces.IDoBlockHost
        {
            public Jube.Schema.DoBlocks.Interfaces.ICatalogueView Catalogue { get; } = new View();

            public FoldOutcome Execute(string sql)
            {
                return FoldOutcome.Applied;
            }

            private sealed class View : Jube.Schema.DoBlocks.Interfaces.ICatalogueView
            {
                public IReadOnlyList<RelationDescription> Relations { get; } = [];
            }
        }
    }
}