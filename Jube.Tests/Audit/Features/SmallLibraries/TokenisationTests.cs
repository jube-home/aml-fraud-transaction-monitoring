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
using Xunit;

namespace Jube.Test.Audit.Features.SmallLibraries
{
    [Trait("Category", "Unit")]
    public sealed class TokenisationTests
    {
        public static IEnumerable<object[]> Messages()
        {
            yield return ["Dear [@Name@], your [@Amount@] on [@Name@]", new[] { "Name", "Amount", "Name" }];
            yield return ["no tokens", System.Array.Empty<string>()];
            yield return ["", System.Array.Empty<string>()];
            yield return ["[@A@][@B@]", new[] { "A", "B" }];
            yield return ["[@with space@]", new[] { "with space" }];
        }

        [Theory]
        [MemberData(nameof(Messages))]
        public void TokensAreReturnedInOrderWithDuplicatesKept(string message, string[] expected)
        {
            Jube.Tokenisation.Tokenisation.ReturnTokens(message).Should().Equal(expected);
        }
    }
}
