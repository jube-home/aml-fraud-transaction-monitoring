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
using Jube.Service.Query.CaseTriage;
using Xunit;

namespace Jube.Test.AskJooby.PromptAdditions
{
    [Trait("Category", "Unit")]
    public sealed class PromptAdditionComposerTests
    {
        [Fact]
        public void WithNoAdditionsThePromptIsReturnedUnchanged()
        {
            PromptAdditionComposer.Append("Do the task.", []).Should().Be("Do the task.");
        }

        [Fact]
        public void AdditionsAreAppendedAfterThePromptNeverBeforeIt()
        {
            var composed = PromptAdditionComposer.Append("Do the task.", ["Use plain words.", "Keep it short."]);

            composed.Should().StartWith("Do the task.");
            composed.Should().EndWith("\n- Use plain words.\n- Keep it short.");
        }

        [Fact]
        public void TheBlockStatesThatTheRequiredFormatAndTheForbiddenThingsStand()
        {
            PromptAdditionComposer.Block(["X."]).Should()
                .Contain("never changes the reply format they require, what they forbid");
        }

        [Fact]
        public void ATriageWithoutAdditionsKeepsItsDefinitionHashAndOneWithAdditionsHasAnother()
        {
            var plain = CaseTriagePrompt.ForCase("k", "v", 1);
            var extended = PromptAdditionComposer.Append(plain, ["Prefer inconclusive."]);

            CaseTriagePrompt.DefinitionHash(PromptAdditionComposer.Append(plain, [])).Should()
                .Be(CaseTriagePrompt.DefinitionHash(plain));
            CaseTriagePrompt.DefinitionHash(extended).Should().NotBe(CaseTriagePrompt.DefinitionHash(plain));
        }

        [Fact]
        public void TheJsonContractOfTheTriageStaysBeforeTheAdditionsSoTheyCannotReshapeIt()
        {
            var extended = PromptAdditionComposer.Append(CaseTriagePrompt.ForCase("k", "v", 1), ["Reply in prose."]);

            extended.IndexOf("exactly this shape", System.StringComparison.Ordinal).Should()
                .BeLessThan(extended.IndexOf("Reply in prose.", System.StringComparison.Ordinal));
        }
    }
}
