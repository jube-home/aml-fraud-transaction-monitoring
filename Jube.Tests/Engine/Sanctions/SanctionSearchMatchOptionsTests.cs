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
using Jube.Dto.Invoke;
using Jube.Engine.Sanctions.Models;
using Jube.Service.Invoke;
using Xunit;

namespace Jube.Test.Engine.Sanctions
{
    [Trait("Category", "Unit")]
    public sealed class SanctionSearchMatchOptionsTests
    {
        [Fact]
        public void ARequestWithoutTheMatchingOptionsKeepsTheEngineDefaults()
        {
            var options = InvokeService.SanctionMatchOptionsOf(new SanctionSearchRequestDto
            {
                MultiPartString = "Ivan Petrov"
            });

            options.Should().Be(new SanctionMatchOptions());
        }

        [Fact]
        public void TheMatchingOptionsOfTheRequestReachTheEngine()
        {
            var options = InvokeService.SanctionMatchOptionsOf(new SanctionSearchRequestDto
            {
                MultiPartString = "Ivan Petrov", MatchAlgorithmId = "3", MinimumSimilarity = "0.75",
                Transliterate = "true"
            });

            options.Should().Be(new SanctionMatchOptions(SanctionMatchOptions.TokenSet, 0.75, true));
        }
    }
}
