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
using FluentAssertions;
using Jube.Engine.AdvancedAnalytics.Models;
using Jube.Engine.AdvancedAnalytics.Regression;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Newtonsoft.Json;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Sync
{
    [Trait("Category", "Unit")]
    public sealed class AdvancedAnalyticsVariableRowsAuditTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AMissingVariablesDocumentIsRefusedWithTheNoVariablesMessage(string? json)
        {
            var act = () => SyncAskJoobyAnalyticsInstancesExtensions.ParseVariableRows(json!);

            act.Should().Throw<JsonException>().WithMessage("The version has no variables json.");
        }

        [Fact]
        public void ADocumentOfJsonNullIsRefusedAsEmptyAndGarbageIsRefusedAsAParseFailure()
        {
            var empty = () => SyncAskJoobyAnalyticsInstancesExtensions.ParseVariableRows("null");
            var garbage = () => SyncAskJoobyAnalyticsInstancesExtensions.ParseVariableRows("not json");

            empty.Should().Throw<JsonException>().WithMessage("The version variables json is empty.");
            garbage.Should().Throw<JsonException>();
        }

        [Fact]
        public void AValidArrayOfTwoRowsIsReadBackInOrderWithItsNamesAndProcessingTypes()
        {
            var json = AdvancedAnalyticsEvidenceJson.Serialise(new List<AdvancedAnalyticsVariableRow>
            {
                new() { Name = "Amount", ProcessingTypeId = 1 },
                new() { Name = "Velocity", ProcessingTypeId = 3 }
            });

            var rows = SyncAskJoobyAnalyticsInstancesExtensions.ParseVariableRows(json);

            rows.Should().HaveCount(2);
            rows[0].Name.Should().Be("Amount");
            rows[0].ProcessingTypeId.Should().Be(1);
            rows[1].Name.Should().Be("Velocity");
            rows[1].ProcessingTypeId.Should().Be(3);
        }
    }
}
