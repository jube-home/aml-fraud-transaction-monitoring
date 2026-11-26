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
using Jube.AskJooby.Prompts;
using Jube.AskJooby.Prompts.Models;
using Xunit;

namespace Jube.Test.AskJooby.PromptAdditions
{
    [Trait("Category", "Unit")]
    public sealed class PromptAdditionSetTests
    {
        private static PromptAdditionSet Set(params (string Scope, string Body)[] items)
        {
            return new PromptAdditionSet([.. items.Select(i => new AgentPromptAddition(i.Scope, i.Body))]);
        }

        [Fact]
        public void AnEmptySetHasNoHashAndLeavesTheSettingsStampAlone()
        {
            PromptAdditionSet.Empty.Hash.Should().BeNull();
            PromptAdditionSet.Empty.FoldInto("ab12cd34ef56ab78").Should().Be("ab12cd34ef56ab78");
            Set().Hash.Should().BeNull();
        }

        [Fact]
        public void TheHashIsSixteenLowerCaseHexCharactersAndStable()
        {
            var hash = Set(("All", "Be brief.")).Hash;

            hash.Should().MatchRegex("^[0-9a-f]{16}$");
            Set(("All", "Be brief.")).Hash.Should().Be(hash);
        }

        [Fact]
        public void TheHashChangesWithTheBodyTheScopeAndTheOrder()
        {
            var baseline = Set(("All", "One."), ("Triage", "Two.")).Hash;

            Set(("All", "One!"), ("Triage", "Two.")).Hash.Should().NotBe(baseline);
            Set(("Narrative", "One."), ("Triage", "Two.")).Hash.Should().NotBe(baseline);
            Set(("Triage", "Two."), ("All", "One.")).Hash.Should().NotBe(baseline);
        }

        [Fact]
        public void TheHashCannotBeForgedByMovingTextAcrossTheBoundaryBetweenAdditions()
        {
            Set(("All", "ab"), ("All", "c")).Hash.Should().NotBe(Set(("All", "a"), ("All", "bc")).Hash);
        }

        [Fact]
        public void ForReturnsOnlyTheBodiesOfThatScopeInOrder()
        {
            var set = Set(("All", "A"), ("Narrative", "N1"), ("Triage", "T"), ("Narrative", "N2"));

            set.For("Narrative").Should().Equal("N1", "N2");
            set.For("case-analyst").Should().BeEmpty();
        }

        [Fact]
        public void HashForCoversOnlyThatScopeAndIsNullWhenThereIsNone()
        {
            var set = Set(("All", "A"), ("Narrative", "N"));

            set.HashFor("Narrative").Should().Be(Set(("Narrative", "N")).Hash);
            set.HashFor("Triage").Should().BeNull();
        }

        [Fact]
        public void FoldingIntoTheStampChangesItAndDependsOnTheAdditions()
        {
            var one = Set(("All", "A"));
            var two = Set(("All", "B"));

            one.FoldInto("stamp").Should().NotBe("stamp");
            one.FoldInto("stamp").Should().NotBe(two.FoldInto("stamp"));
            one.FoldInto("stamp").Should().Be(Set(("All", "A")).FoldInto("stamp"));
            one.FoldInto("stamp").Should().HaveLength(16);
        }
    }
}
