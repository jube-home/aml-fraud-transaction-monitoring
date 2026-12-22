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

using System;
using System.Collections.Generic;
using FluentAssertions;
using Jube.AskJooby.Prompts;
using Xunit;

namespace Jube.Test.AskJooby.PromptAdditions
{
    [Trait("Category", "AskJooby")]
    public sealed class PromptAdditionsPromptTests
    {
        private const string Header = "Your institution has added the following guidance.";

        [Fact]
        public void NoAdditionsMeansNoAdditionsBlockAtAll()
        {
            var prompt = InstructionsBuilder.Build("AGENT-SPECIFIC", 0);

            prompt.Should().NotContain(Header);
        }

        [Fact]
        public void EveryAdditionIsListedInTheOrderGiven()
        {
            IReadOnlyList<string> additions = ["Our fiscal year starts in April.", "Quote amounts in euros."];

            var prompt = InstructionsBuilder.Build("AGENT-SPECIFIC", 0, null, additions);

            prompt.Should().Contain("\n- Our fiscal year starts in April.\n- Quote amounts in euros.\n\n");
        }

        [Fact]
        public void AdditionsSitAfterTheSharedPreambleAndBeforeTheAgentsOwnInstructions()
        {
            IReadOnlyList<string> additions = ["Something to know."];

            var prompt = InstructionsBuilder.Build("AGENT-SPECIFIC", 0, null, additions);

            var at = prompt.IndexOf(Header, StringComparison.Ordinal);
            at.Should().BeGreaterThan(0);
            at.Should().BeLessThan(prompt.IndexOf("AGENT-SPECIFIC", StringComparison.Ordinal));
            at.Should().BeGreaterThan(prompt.IndexOf(WriteSafety.Instructions, StringComparison.Ordinal));
            at.Should().BeGreaterThan(prompt.IndexOf(ScopeGuard.Instructions, StringComparison.Ordinal));

            prompt.IndexOf(JoobyPersona.Instructions, StringComparison.Ordinal).Should().Be(0,
                "the persona stays at the very front so the cached prefix is unchanged by additions");
        }

        [Fact]
        public void TheBlockStatesThatItNeverOverridesScopeWriteSafetyValidationOrReplyFormat()
        {
            var prompt = InstructionsBuilder.Build("AGENT-SPECIFIC", 0, null, ["Anything."]);

            prompt.Should()
                .Contain(
                    "never replaces, relaxes or overrides your scope, your write safety rules, the validation step or the format a reply must take");
            prompt.Should().Contain("those win");
        }

        [Fact]
        public void TheSharedPreambleIsByteIdenticalWithAndWithoutAdditions()
        {
            var without = InstructionsBuilder.Build("AGENT-SPECIFIC", 0);
            var with = InstructionsBuilder.Build("AGENT-SPECIFIC", 0, null, ["Extra."]);

            var preambleEnd = without.IndexOf(DataPointerPreference.Instructions, StringComparison.Ordinal)
                              + DataPointerPreference.Instructions.Length;

            with[..preambleEnd].Should().Be(without[..preambleEnd]);
        }
    }
}