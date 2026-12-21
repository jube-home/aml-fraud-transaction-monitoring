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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Schema.Reporting;
using Jube.Schema.Statements.Models;
using Xunit;
using Xunit.Abstractions;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class RecordedStatementParsingTests(SchemaRecordingFixture fx, ITestOutputHelper output)
    {
        // ReSharper disable once CollectionNeverUpdated.Local
        private static readonly Dictionary<(long Version, int Ordinal), string> knownUnparseable = new();

        [Fact]
        public void EveryRecordedStatementParsesOrIsOnTheAssertedListOfKnownUnparseableStatements()
        {
            var unexpected = fx.Parsed.Failures
                .Where(f => !knownUnparseable.ContainsKey((f.MigrationVersion, f.RecordedOrdinal)))
                .Select(f =>
                    $"{f.MigrationVersion} {f.MigrationName}#{f.RecordedOrdinal}: {f.Message} :: {f.TextStart}")
                .ToList();

            unexpected.Should()
                .BeEmpty(
                    "a statement the Postgres parser rejects must be classified in the known list with its reason");
        }

        [Fact]
        public void EveryEntryOnTheKnownUnparseableListStillFails()
        {
            var failing = fx.Parsed.Failures.Select(f => (f.MigrationVersion, f.RecordedOrdinal)).ToHashSet();

            knownUnparseable.Keys.Where(key => !failing.Contains(key)).Should().BeEmpty();
        }

        [Fact]
        public void EveryRecordedTextProducesAtLeastOneParsedStatement()
        {
            var parsedTexts = fx.Parsed.Statements.Select(s => (s.MigrationVersion, s.RecordedOrdinal)).ToHashSet();

            var missing = fx.First.SelectMany(m => m.Statements.Select(s => (m.Version, s.Ordinal, m.Name)))
                .Where(t => !parsedTexts.Contains((t.Version, t.Ordinal)))
                .ToList();

            missing.Should().BeEmpty();
        }

        [Fact]
        public void TheStatementsByKindAddUpToTheParsedStatements()
        {
            fx.Report.StatementsByKind.Values.Sum().Should().Be(fx.Report.ParsedStatements);
            fx.Report.RecordedTexts.Should().Be(fx.First.Sum(m => m.Statements.Count));
        }

        [Fact]
        public void EveryCommentOnATableOrAColumnArrivesAsALiteralStatementOrInsideADoBlock()
        {
            var literal = fx.Report.StatementsByKind.GetValueOrDefault(StatementKind.CommentOnTable)
                          + fx.Report.StatementsByKind.GetValueOrDefault(StatementKind.CommentOnColumn);

            fx.Report.LiteralComments.Should().Be(literal);
        }

        [Fact]
        public void TemporaryFunctionsAreSeparatedFromPermanentFunctions()
        {
            fx.Parsed.Statements.Where(s => s.Kind == StatementKind.CreateFunction).Should().BeEmpty(
                "a permanent function would be schema; only pg_temp seed helpers are expected");

            fx.Report.StatementsByKind[StatementKind.CreateTemporaryFunction].Should().BeGreaterThan(0);
        }

        [Fact]
        public void TheReportIsRenderedForTheRecord()
        {
            var text = RecordingReportRenderer.Render(fx.Report);

            output.WriteLine(text);

            text.Should().Contain("Migrations: " + fx.First.Count);
        }
    }
}