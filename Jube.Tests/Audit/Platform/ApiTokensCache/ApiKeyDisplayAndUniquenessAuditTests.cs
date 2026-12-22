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
using Jube.Service.ApiTokensCache;
using Xunit;

namespace Jube.Test.Audit.Platform.ApiTokensCache
{
    [Trait("Category", "Unit")]
    public sealed class ApiKeyDisplayAndUniquenessAuditTests
    {
        private const string Secret = "ZzTestHmacSecret0123456789";

        [Fact]
        public void TheParsedDisplayEndsWithAnEllipsisWhileTheGeneratedDisplayIsTheBareEightCharacters()
        {
            var issued = ApiKeyHelper.Generate("ZzTestApiUser", Secret);

            ApiKeyHelper.TryParse(issued.ApiKey, Secret, out var components).Should().BeTrue();

            issued.ApiKeyDisplay.Should().Be(issued.ApiKey[..8]);
            components!.ApiKeyDisplay.Should().Be(issued.ApiKey[..8] + "…");
        }

        [Fact]
        public void ThousandKeysForTheSameUserAreDistinctAndEveryOneParses()
        {
            var issued = Enumerable.Range(0, 1000).Select(_ => ApiKeyHelper.Generate("ZzTestApiUser", Secret)).ToList();

            issued.Select(i => i.ApiKey).Distinct().Should().HaveCount(1000);
            issued.Select(i => i.ApiKeyHash).Distinct().Should().HaveCount(1000);
            issued.All(i => ApiKeyHelper.TryParse(i.ApiKey, Secret, out _)).Should().BeTrue();
        }
    }
}