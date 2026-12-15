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
using Jube.Schema.Recording;
using Jube.Schema.Statements.Models;
using Xunit;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class RecordingDeterminismTests(SchemaRecordingFixture fx)
    {
        [Fact]
        public void TwoRecordingsOfTheWholeAssemblyAreByteForByteIdentical()
        {
            var first = RecordingSerialiser.Serialise(fx.First);
            var second = RecordingSerialiser.Serialise(fx.Second);

            second.Should().Be(first);
            System.Text.Encoding.UTF8.GetBytes(second).Should().Equal(System.Text.Encoding.UTF8.GetBytes(first));
        }

        [Fact]
        public void EveryStatementThatDiffersBetweenTwoRecordingsIsFlaggedVolatile()
        {
            for (var i = 0; i < fx.First.Count; i++)
            {
                fx.First[i].Statements.Should().HaveSameCount(fx.Second[i].Statements, fx.First[i].Name);

                for (var j = 0; j < fx.First[i].Statements.Count; j++)
                {
                    var differs = !string.Equals(fx.First[i].Statements[j].Text, fx.Second[i].Statements[j].Text,
                        StringComparison.Ordinal);

                    if (differs)
                    {
                        fx.First[i].Statements[j].IsVolatile.Should().BeTrue(
                            $"{fx.First[i].Name} statement {j + 1} differs between recordings");
                    }
                }
            }
        }

        [Fact]
        public void OnlyDataStatementsAreEverVolatileNeverSchemaStatements()
        {
            var schemaKinds = new[]
            {
                StatementKind.CreateTable, StatementKind.AlterTable, StatementKind.CreateIndex,
                StatementKind.DropIndex, StatementKind.DropTable, StatementKind.DropOther,
                StatementKind.CommentOnTable, StatementKind.CommentOnColumn, StatementKind.CommentOnOther,
                StatementKind.Rename
            };

            fx.Parsed.Statements.Where(s => s.IsVolatile).Select(s => s.Kind).Should()
                .NotContain(kind => schemaKinds.Contains(kind));

            fx.Parsed.Statements.Where(s => s is { IsVolatile: true, DoBlock: not null })
                .Select(s => s.DoBlock!.BodyKind)
                .Should().NotContain(kind => kind != DoBlockBodyKind.DataWork);
        }

        [Fact]
        public void AVolatileStatementIsRenderedAsAPlaceholderInTheStableForm()
        {
            var volatileStatement = fx.First.SelectMany(m => m.Statements).First(s => s.IsVolatile);

            volatileStatement.StableText.Should().StartWith("-- volatile statement");
            volatileStatement.StableText.Should().NotContain(volatileStatement.Text);
        }

        [Fact]
        public void NoMigrationChangesItsNumberOfStatementsBetweenRecordings()
        {
            fx.First.SelectMany(m => m.Limitations).Select(l => l.Kind).Should()
                .NotContain(Jube.Schema.Recording.Models.RecordingLimitationKind.NonDeterministicStructure);
        }
    }
}