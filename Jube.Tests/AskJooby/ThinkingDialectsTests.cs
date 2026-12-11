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

using System;
using System.Collections.Generic;
using FluentAssertions;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Reasoning.Models;
using Jube.AskJooby.Settings;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class ThinkingDialectsTests
    {
        private static AskJoobySettingsSnapshot Snapshot(string chat, string? other)
        {
            var values = new Dictionary<string, string>
            {
                ["AskJoobyThinkingDialect"] = chat
            };

            if (other is not null)
            {
                values["AskJoobyValidationThinkingDialect"] = other;
            }

            return AskJoobySettingsSnapshot.FromEnvironment(key => values.GetValueOrDefault(key));
        }

        [Theory]
        [InlineData("1", ThinkingDialect.DeepSeek)]
        [InlineData("2", ThinkingDialect.None)]
        [InlineData("3", ThinkingDialect.ReasoningEffort)]
        [InlineData("4", ThinkingDialect.OpenRouterReasoning)]
        [InlineData("5", ThinkingDialect.EnableThinkingFlag)]
        [InlineData("6", ThinkingDialect.ChatTemplateKwargs)]
        public void EachIdResolvesToItsDialect(string id, ThinkingDialect expected)
        {
            ThinkingDialects.Resolve(Snapshot("1", id), "AskJoobyValidationThinkingDialect").Should().Be(expected);
        }

        [Fact]
        public void ZeroMeansTheSameAsTheChatModel()
        {
            ThinkingDialects.Resolve(Snapshot("4", "0"), "AskJoobyValidationThinkingDialect")
                .Should().Be(ThinkingDialect.OpenRouterReasoning);
        }

        [Fact]
        public void AnUnsetValidatorDialectFollowsTheChatModel()
        {
            ThinkingDialects.Resolve(Snapshot("5", null), "AskJoobyValidationThinkingDialect")
                .Should().Be(ThinkingDialect.EnableThinkingFlag);
        }

        [Fact]
        public void TheChatDefaultIsOpenRouterReasoningSoReasoningCanBeSwitchedOffOnTheShippedEndpoint()
        {
            ThinkingDialects.Resolve(AskJoobySettingsSnapshot.FromEnvironment(null), "AskJoobyThinkingDialect")
                .Should().Be(ThinkingDialect.OpenRouterReasoning);
        }
    }
}
