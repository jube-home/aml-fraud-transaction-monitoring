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
using Xunit;

namespace Jube.Test.Infrastructure.LiveModel
{
    [Trait("Category", "Unit")]
    public sealed class LiveModelOptInTests
    {
        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData("0", false)]
        [InlineData("True", false)]
        [InlineData("1", true)]
        public void OnlyTheExplicitValueOptsIn(string? value, bool expected)
        {
            LiveModelOptIn.IsEnabled(value).Should().Be(expected);
        }

        [Theory]
        [InlineData("AskJoobyApiKey", true)]
        [InlineData("AskJoobyEmbeddingApiKey", true)]
        [InlineData("AskJoobyRerankerApiKey", true)]
        [InlineData("AskJoobyWebSearchApiKey", true)]
        [InlineData("AskJoobyApiEndpoint", false)]
        [InlineData("ApiHmacKey", false)]
        public void EveryAskJoobyKeyIsWithheld(string name, bool expected)
        {
            LiveModelOptIn.IsModelKey(name).Should().Be(expected);
        }
    }
}
