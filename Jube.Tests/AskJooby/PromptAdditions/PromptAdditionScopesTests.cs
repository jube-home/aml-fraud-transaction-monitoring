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
using Jube.AskJooby.Prompts;
using Xunit;

namespace Jube.Test.AskJooby.PromptAdditions
{
    [Trait("Category", "Unit")]
    public sealed class PromptAdditionScopesTests
    {
        [Fact]
        public void TheKnownScopesIncludeTheThreeFixedOnesAndTheSpecialistsButNotTheValidator()
        {
            var known = PromptAdditionScopes.Known();

            known.Should().Contain(["All", "Narrative", "Triage", "general", "researcher"]);
            known.Should().NotContain("validator");
            known.Should().OnlyHaveUniqueItems();
        }

        [Theory]
        [InlineData("All", true)]
        [InlineData("Narrative", true)]
        [InlineData("Triage", true)]
        [InlineData("general", true)]
        [InlineData("validator", false)]
        [InlineData("all", false)]
        [InlineData("not-an-agent", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void OnlyAKnownScopeIsAccepted(string? scope, bool expected)
        {
            PromptAdditionScopes.IsKnown(scope).Should().Be(expected);
        }

        [Fact]
        public void AnAllAdditionReachesEveryAgentAnAgentAdditionReachesOnlyThatAgent()
        {
            PromptAdditionScopes.AppliesToAgent("All", "general").Should().BeTrue();
            PromptAdditionScopes.AppliesToAgent("general", "general").Should().BeTrue();
            PromptAdditionScopes.AppliesToAgent("general", "researcher").Should().BeFalse();
        }

        [Fact]
        public void TheNarrativeAndTriageScopesNeverReachAnAgentPrompt()
        {
            PromptAdditionScopes.AppliesToAgent("Narrative", "general").Should().BeFalse();
            PromptAdditionScopes.AppliesToAgent("Triage", "general").Should().BeFalse();
        }
    }
}
