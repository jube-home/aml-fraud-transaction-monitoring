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
using System.Linq;
using FluentAssertions;
using Jube.Schema.Statements.Models;
using Xunit;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class DoBlockInventoryTests(SchemaRecordingFixture fx)
    {
        private static readonly (string Migration, DoBlockBodyKind Kind, int Count)[] known =
        [
            ("AddImplicitAsyncRecallAndTimeoutFeatures", DoBlockBodyKind.DataWork, 1),
            ("AddNamePartialUniqueIndexes", DoBlockBodyKind.DataWork, 7),
            ("AddUserRegistryNameUniqueIndex", DoBlockBodyKind.DataWork, 1),
            ("CreateAskJoobyRoutingTable", DoBlockBodyKind.DynamicDdl, 7),
            ("CreateAskJoobyWorkflowStepTable", DoBlockBodyKind.DynamicDdl, 5),
            ("RenameEntityAnalysisModelBacktestRunToInstance", DoBlockBodyKind.LoopedDynamicDdl, 1),
            ("RenameSuppressionToOverride", DoBlockBodyKind.LiteralDdl, 26),
            ("AddSchemaColumnCommentsForFlags", DoBlockBodyKind.LoopedDynamicDdl, 7),
            ("AddSchemaColumnCommentsForEnumerations", DoBlockBodyKind.DynamicDdl, 36),
            ("AddSchemaColumnCommentsForRemainingEnumerations", DoBlockBodyKind.DynamicDdl, 37),
            ("AddSchemaTableComments", DoBlockBodyKind.DynamicDdl, 263),
            ("CreateAskJoobyWebSearchCallTable", DoBlockBodyKind.DynamicDdl, 2),
            ("CreateAskJoobyOpenCorporatesCallTable", DoBlockBodyKind.DynamicDdl, 3),
            ("CreateAskJoobyAgentGuardRuleTable", DoBlockBodyKind.DynamicDdl, 3),
            ("CreateAskJoobyErrataTable", DoBlockBodyKind.DynamicDdl, 4),
            ("CreateAskJoobyAgentGuardRejectionTable", DoBlockBodyKind.DynamicDdl, 5),
            ("DatabaseMigration", DoBlockBodyKind.LoopedDynamicDdl, 4),
            ("DatabaseMigration", DoBlockBodyKind.LiteralDdl, 1),
            ("DatabaseMigration", DoBlockBodyKind.DataWork, 3),
            ("DatabaseMigration", DoBlockBodyKind.Other, 3),
            ("SeedDemonstration", DoBlockBodyKind.DataWork, 91),
            ("SeedDemonstration", DoBlockBodyKind.LiteralDdl, 2)
        ];

        [Fact]
        public void EveryDoBlockOfEveryMigrationIsInTheClassifiedInventory()
        {
            var actual = fx.Report.DoBlocks
                .GroupBy(d => (d.MigrationName, d.Analysis.BodyKind))
                .Select(g => (g.Key.MigrationName, g.Key.BodyKind, g.Count()))
                .OrderBy(t => t.MigrationName, StringComparer.Ordinal).ThenBy(t => t.BodyKind)
                .ToList();
            var expected = known.OrderBy(t => t.Migration, StringComparer.Ordinal).ThenBy(t => t.Kind).ToList();

            actual.Should().Equal(expected,
                "a DO block is opaque to the parser: a new one must be classified here as dynamic DDL, looped dynamic DDL, literal DDL or data work before the build accepts it");
        }

        [Fact]
        public void NoDoBlockBodyFailsToParseAsPlpgsql()
        {
            fx.Report.DoBlocks.Should().NotContain(d => d.Analysis.BodyKind == DoBlockBodyKind.Unparseable);
        }

        [Fact]
        public void TheInventoryNamesEachBodyKindWithItsCount()
        {
            fx.Report.DoBlocksByBodyKind.Values.Sum().Should().Be(fx.Report.DoBlocks.Count);
            fx.Report.DoBlocks.Should().HaveCount(known.Sum(k => k.Count));
        }

        [Fact]
        public void EveryDoBlockThatCommentsAColumnOrATableIsDynamicBecauseTheCommentIsFormatted()
        {
            fx.Report.DoBlocks.Where(d => d.Analysis.Features.HasFlag(DoBlockFeatures.Comment) &&
                                          d.Analysis.Features.HasFlag(DoBlockFeatures.DynamicExecute))
                .Should().OnlyContain(d => d.Analysis.BodyKind == DoBlockBodyKind.DynamicDdl
                                           || d.Analysis.BodyKind == DoBlockBodyKind.LoopedDynamicDdl);
        }

        [Fact]
        public void TheCommentsReachedThroughDoBlocksAreCountedSeparatelyFromTheLiteralOnes()
        {
            fx.Report.LiteralComments.Should().BeGreaterThan(0);
            fx.Report.CommentStatementsInDoBlocks.Should().Be(
                fx.Report.DoBlocks.Sum(d => d.Analysis.CommentStatementCount));
            fx.Report.CommentStatementsInDoBlockLoops.Should().BeLessThanOrEqualTo(
                fx.Report.CommentStatementsInDoBlocks);
        }
    }
}
