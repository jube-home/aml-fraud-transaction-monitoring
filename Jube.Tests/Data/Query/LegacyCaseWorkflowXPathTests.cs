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
using Jube.Data.Query.GetCaseWorkflowXPathByCaseWorkflowIdQuery.Models;
using Newtonsoft.Json.Linq;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.LegacyExtraction
{
    [Trait("Category", "Unit")]
    public sealed class LegacyCaseWorkflowXPathTests
    {
        private static readonly JObject archive = JObject.Parse(
            "{\"payload\":{\"AccountId\":\"Test1\",\"card\":{\"bin\":\"411111\"}},\"bin\":\"top\"}");

        [Theory]
        [InlineData("payload.card.bin", "411111")]
        [InlineData("$.payload.card.bin", "411111")]
        [InlineData("payload.AccountId", "Test1")]
        [InlineData("$.payload.AccountId", "Test1")]
        [InlineData("data.bin", "top")]
        public void AnExtractionWithNoSourceIsReadByItsStoredPathAsVersionOneDid(string xPath, string expected)
        {
            var dto = LegacyCaseWorkflowXPath.ToDto("Bin", xPath, 0);

            dto.Should().NotBeNull();
            dto.Select(archive)!.Value<string>().Should().Be(expected);
        }

        [Fact]
        public void TheStoredDrillFlagIsKept()
        {
            LegacyCaseWorkflowXPath.ToDto("Account", "payload.AccountId", 1).Drill.Should().BeTrue();
            LegacyCaseWorkflowXPath.ToDto("Account", "payload.AccountId", 0).Drill.Should().BeFalse();
            LegacyCaseWorkflowXPath.ToDto("Account", "payload.AccountId", null).Drill.Should().BeFalse();
        }

        [Fact]
        public void TheRowIsMarkedAsHavingNoNamedSourceAndCarriesNoExpression()
        {
            var dto = LegacyCaseWorkflowXPath.ToDto("Bin", "payload.card.bin", 1);

            dto.SourceNotNamed.Should().BeTrue();
            dto.Expression.Should().BeNull();
            dto.XPath.Should().Be("payload.card.bin");
        }

        [Theory]
        [InlineData("Account", "payload.AccountId", "AccountId")]
        [InlineData("Account", "$.payload.AccountId", "AccountId")]
        [InlineData("Bin", "payload.card.bin", "Bin")]
        public void TheDrillKeyIsThePayloadMemberWhereThePathNamesOneAndTheNameOtherwise(string name,
            string xPath, string key)
        {
            LegacyCaseWorkflowXPath.ToDto(name, xPath, 1).Key.Should().Be(key);
        }

        [Fact]
        public void APathThatSelectsNothingYieldsNoValueRatherThanFailing()
        {
            LegacyCaseWorkflowXPath.ToDto("Missing", "payload.card.cvv", 0).Select(archive).Should().BeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ARowWithNoStoredPathIsStillLeftOut(string xPath)
        {
            LegacyCaseWorkflowXPath.ToDto("Nothing", xPath, 1).Should().BeNull();
        }
    }
}
