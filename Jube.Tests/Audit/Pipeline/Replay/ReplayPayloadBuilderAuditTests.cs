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
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Data.Reporting.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayPayloadBuilderAuditTests
    {
        private static readonly DateTime reference = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private static ReplayPayloadBuilder Builder()
        {
            var snapshot = new EntityAnalysisModel().Snapshot;
            snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
                { Name = "Amount", DataTypeId = 3 });
            snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
                { Name = "Count", DataTypeId = 2 });
            snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
                { Name = "When", DataTypeId = 4 });
            snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
                { Name = "Flag", DataTypeId = 5 });
            snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
                { Name = "Name", DataTypeId = 1 });
            snapshot.EntityAnalysisModelInlineFunctions.Add(new EntityAnalysisModelInlineFunction { Name = "Derived" });

            return new ReplayPayloadBuilder(snapshot, new References { ReferenceDateName = "TxnDateTime" });
        }

        private static ArchivedTransactionRow Row(string json)
        {
            return new ArchivedTransactionRow(Guid.NewGuid(), reference, reference, json);
        }

        [Fact]
        public void EachArchivedFieldIsConvertedToItsDeclaredTypeAndInlineFunctionResultsAreLeftToBeRecomputed()
        {
            var result = Builder().Build(Row(
                """{"payload":{"Amount":"12.50","Count":3.0,"When":"2026-01-02T03:04:05Z","Flag":"yes","Name":7,"Derived":99,"Extra":"kept"}}"""));

            using var scope = new AssertionScope();
            result.Error.Should().Be(ReplayRowError.None);
            result.Payload["Amount"].AsDouble().Should().Be(12.5);
            result.Payload["Count"].AsInt().Should().Be(3);
            result.Payload["When"].AsDateTime().Should().Be(reference);
            result.Payload["Flag"].AsBool().Should().BeTrue();
            result.Payload["Name"].AsString().Should().Be("7");
            result.Payload.ContainsKey("Derived").Should().BeFalse();
            result.Payload["Extra"].AsString().Should().Be("kept");
            result.Payload["TxnDateTime"].AsDateTime().Should().Be(reference);
        }

        [Fact]
        public void AFieldMissingFromTheArchivedDocumentAddsNothingAndNoDefaultIsApplied()
        {
            var result = Builder().Build(Row("""{"payload":{"Count":3}}"""));

            using var scope = new AssertionScope();
            result.Error.Should().Be(ReplayRowError.None);
            result.Payload.ContainsKey("Amount").Should().BeFalse();
        }

        [Fact]
        public void ADocumentThatIsNotJsonIsReportedUnreadableAndAFieldThatCannotConvertNamesTheField()
        {
            var unreadable = Builder().Build(Row("not json"));
            var bad = Builder().Build(Row("""{"payload":{"Amount":"abc"}}"""));

            using var scope = new AssertionScope();
            unreadable.Error.Should().Be(ReplayRowError.DocumentUnreadable);
            unreadable.Payload.Should().BeNull();
            bad.Error.Should().Be(ReplayRowError.FieldDoesNotConvert);
            bad.Field.Should().Be("Amount");
        }
    }
}