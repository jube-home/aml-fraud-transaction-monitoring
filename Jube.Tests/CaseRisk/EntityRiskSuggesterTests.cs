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
using Jube.CaseRisk;
using Jube.CaseRisk.Models;
using Jube.Dto.Options;
using Xunit;

namespace Jube.Test.CaseRisk
{
    [Trait("Category", "Unit")]
    public class EntityRiskSuggesterTests
    {
        [Theory]
        [InlineData(0, 0, 0, null, 0, null, new int[0])]
        [InlineData(1, 1, 1, null, 0, 3, new[] { 1 })]
        [InlineData(1, 1, 0, null, 0, 2, new[] { 2 })]
        [InlineData(0, 0, 0, null, 2, 3, new[] { 3 })]
        [InlineData(0, 0, 0, 2, 0, 2, new[] { 4 })]
        [InlineData(0, 0, 0, 3, 0, null, new int[0])]
        [InlineData(0, 0, 0, 0, 0, null, new int[0])]
        [InlineData(4, 0, 0, null, 0, 1, new[] { 5 })]
        [InlineData(4, 0, 0, 1, 1, 3, new[] { 3, 4, 5 })]
        public void SuggestsTheHighestTierAnyFactorGives(int closed, int confirmed, int recent, int? distance,
            int sanctions, int? expectedTier, int[] expectedFactors)
        {
            var suggestion = EntityRiskSuggester.Suggest(
                new EntityRiskEvidence(closed, confirmed, recent, distance, sanctions));

            suggestion.TierId.Should().Be(expectedTier);
            suggestion.Factors.Select(f => (int)f).Should().Equal(expectedFactors);
        }

        [Fact]
        public void TheTierIdsAreThoseOfTheEntityRiskTier()
        {
            EntityRiskSuggester.Low.Should().Be((int)EntityRiskTier.Low);
            EntityRiskSuggester.Medium.Should().Be((int)EntityRiskTier.Medium);
            EntityRiskSuggester.High.Should().Be((int)EntityRiskTier.High);
        }
    }
}
