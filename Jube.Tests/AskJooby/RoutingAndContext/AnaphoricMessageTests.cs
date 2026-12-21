/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using FluentAssertions;
using Jube.AskJooby.Routing;
using Xunit;

namespace Jube.Test.AskJooby.RoutingAndContext
{
    [Trait("Category", "Unit")]
    public sealed class AnaphoricMessageTests
    {
        [Theory]
        [InlineData("yes, do that")]
        [InlineData("Yes")]
        [InlineData("go ahead")]
        [InlineData("and for the other model?")]
        [InlineData("what about the second one")]
        [InlineData("do it again")]
        [InlineData("that one please")]
        [InlineData("Try it with a longer window")]
        [InlineData("Why did it fail")]
        [InlineData("this looks wrong, change this")]
        public void AMessageThatPointsBackAtTheLastTurnIsAnaphoric(string message)
        {
            AnaphoricMessage.IsAnaphoric(message).Should().BeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Show me the open cases that fired overnight")]
        [InlineData("Build a logistic regression model from this dataset")]
        [InlineData("Explain which variables drive the fraud classifier")]
        [InlineData(
            "I would like a full description of how payment hold elements are archived so it can be reviewed by compliance")]
        public void AMessageThatCarriesItsOwnSubjectIsNotAnaphoric(string message)
        {
            AnaphoricMessage.IsAnaphoric(message).Should().BeFalse();
        }

        [Fact]
        public void ANullMessageIsNotAnaphoric()
        {
            AnaphoricMessage.IsAnaphoric(null).Should().BeFalse();
        }
    }
}