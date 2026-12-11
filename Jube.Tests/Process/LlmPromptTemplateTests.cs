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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class LlmPromptTemplateTests
    {
        private static Dictionary<string, ProcessVariable> Inputs(params (string Name, string Value)[] inputs)
        {
            return inputs.ToDictionary(i => i.Name, i => ProcessVariable.Text(i.Value));
        }

        [Fact]
        public void APromptWithNoTokenIsSentAsWritten()
        {
            var resolved = LlmPromptTemplate.Resolve("Say hello.", Inputs());

            resolved.Refusal.Should().BeNull();
            resolved.Prompt.Should().Be("Say hello.");
            resolved.Values.Should().BeEmpty();
        }

        [Fact]
        public void EveryOccurrenceIsReplacedOnceAndAValueIsNeverReadAsATemplate()
        {
            var resolved = LlmPromptTemplate.Resolve("[@a@] then [@b@] then [@a@]",
                Inputs(("a", "[@b@]"), ("b", "two")));

            resolved.Prompt.Should().Be("[@b@] then two then [@b@]");
            resolved.Values.Should().BeEquivalentTo("[@b@]", "two");
        }

        [Theory]
        [InlineData("[@missing@]")]
        [InlineData("[@bad name@]")]
        [InlineData("[@1a@]")]
        [InlineData("[@status]")]
        [InlineData("[@prompt@]")]
        [InlineData("[@responseFormat@]")]
        [InlineData("[@responseFields@]")]
        public void AnUnknownMalformedOrReservedTokenRefuses(string template)
        {
            var resolved = LlmPromptTemplate.Resolve(template,
                Inputs(("status", "x"), ("statu", "x"), ("prompt", "x"), ("responseFormat", "x"),
                    ("responseFields", "x")));

            resolved.Refusal.Should().NotBeNull();
            resolved.Prompt.Should().BeEmpty();
        }

        [Fact]
        public void TheValueLengthTokenCountAndPromptLengthAreBounded()
        {
            LlmPromptTemplate.Resolve("[@a@]",
                    new Dictionary<string, ProcessVariable> { ["a"] = ProcessVariable.Json(new string('x', 2001)) })
                .Refusal.Should().Contain("2000");

            LlmPromptTemplate.Resolve(string.Concat(Enumerable.Repeat("[@a@]", 21)), Inputs(("a", "x")))
                .Refusal.Should().Contain("20");

            var four = string.Concat(Enumerable.Repeat("[@a@]", 4));
            var inputs = Inputs(("a", new string('x', 2000)));

            LlmPromptTemplate.Resolve(four, inputs).Prompt.Should().HaveLength(8000);
            LlmPromptTemplate.Resolve(four + "y", inputs).Refusal.Should().Contain("8000");
        }
    }
}
