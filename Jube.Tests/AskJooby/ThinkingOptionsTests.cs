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
using FluentAssertions;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Reasoning.Models;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class ThinkingOptionsTests
    {
        [Fact]
        public void RawOptionsDefaultsToHighWhenNoEffortIsSupplied()
        {
            var raw = ThinkingOptions.Enabled(ThinkingDialect.DeepSeek, null)!;

#pragma warning disable SCME0001
            raw.Patch.GetString("$.reasoning_effort"u8).Should().Be("high");
            raw.Patch.GetString("$.thinking.type"u8).Should().Be("enabled");
#pragma warning restore SCME0001
        }

        [Theory]
        [InlineData(0, "low")]
        [InlineData(1, "high")]
        [InlineData(2, "xhigh")]
        [InlineData(3, "max")]
        public void RawOptionsMapsTheOrdinalToTheConfirmedDeepSeekEffortWord(int ordinal, string expected)
        {
            var raw = ThinkingOptions.Enabled(ThinkingDialect.DeepSeek, ordinal)!;

#pragma warning disable SCME0001
            raw.Patch.GetString("$.reasoning_effort"u8).Should().Be(expected);
#pragma warning restore SCME0001
        }

        [Fact]
        public void TurningThinkingOffSendsNoEffortAtAll()
        {
            var raw = ThinkingOptions.Disabled(ThinkingDialect.DeepSeek)!;

#pragma warning disable SCME0001
            raw.Patch.GetString("$.thinking.type"u8).Should().Be("disabled");

            raw.Patch.Contains("$.reasoning_effort"u8).Should().BeFalse(
                "the provider enumerates only [low high xhigh max] and answers a request carrying "
                + "anything else with HTTP 400, so a word meaning none does not switch reasoning "
                + "off -- it loses the call entirely, which is worse than reasoning when asked not to");
#pragma warning restore SCME0001
        }

        [Fact]
        public void EveryEffortWordOfferedIsOneTheProviderWillAccept()
        {
            var accepted = new[] { "low", "high", "xhigh", "max" };

            for (var ordinal = 0; ordinal < 4; ordinal++)
            {
#pragma warning disable SCME0001
                accepted.Should().Contain(ThinkingOptions.Enabled(ThinkingDialect.DeepSeek, ordinal)!.Patch
                    .GetString("$.reasoning_effort"u8));
#pragma warning restore SCME0001
            }
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(4)]
        public void RawOptionsFallsBackToHighForAnOutOfRangeOrdinal(int ordinal)
        {
            var raw = ThinkingOptions.Enabled(ThinkingDialect.DeepSeek, ordinal)!;

#pragma warning disable SCME0001
            raw.Patch.GetString("$.reasoning_effort"u8).Should().Be("high");
#pragma warning restore SCME0001
        }

        [Theory]
        [InlineData(ThinkingDialect.ReasoningEffort, 0, "low")]
        [InlineData(ThinkingDialect.ReasoningEffort, 1, "medium")]
        [InlineData(ThinkingDialect.ReasoningEffort, 2, "high")]
        [InlineData(ThinkingDialect.ReasoningEffort, 3, "high")]
        public void TheReasoningEffortDialectSendsOnlyTheEffortWord(ThinkingDialect dialect, int effort,
            string expected)
        {
            var raw = ThinkingOptions.Enabled(dialect, effort)!;

#pragma warning disable SCME0001
            raw.Patch.GetString("$.reasoning_effort"u8).Should().Be(expected);
            raw.Patch.Contains("$.thinking.type"u8).Should().BeFalse();
#pragma warning restore SCME0001
        }

        [Theory]
        [InlineData(0, "low")]
        [InlineData(1, "medium")]
        [InlineData(2, "high")]
        [InlineData(3, "high")]
        public void TheOpenRouterDialectSendsAnEnabledFlagAndAnEffort(int effort, string expected)
        {
            var raw = ThinkingOptions.Enabled(ThinkingDialect.OpenRouterReasoning, effort)!;

#pragma warning disable SCME0001
            raw.Patch.GetBoolean("$.reasoning.enabled"u8).Should().BeTrue();
            raw.Patch.GetString("$.reasoning.effort"u8).Should().Be(expected);
#pragma warning restore SCME0001
        }

        [Fact]
        public void TheOpenRouterDialectSwitchesReasoningOffWithAFlag()
        {
            var raw = ThinkingOptions.Disabled(ThinkingDialect.OpenRouterReasoning)!;

#pragma warning disable SCME0001
            raw.Patch.GetBoolean("$.reasoning.enabled"u8).Should().BeFalse();
            raw.Patch.Contains("$.reasoning.effort"u8).Should().BeFalse();
#pragma warning restore SCME0001
        }

        [Fact]
        public void TheEnableThinkingFlagDialectSendsATopLevelFlagBothWays()
        {
#pragma warning disable SCME0001
            ThinkingOptions.Enabled(ThinkingDialect.EnableThinkingFlag, 1)!.Patch
                .GetBoolean("$.enable_thinking"u8).Should().BeTrue();

            ThinkingOptions.Disabled(ThinkingDialect.EnableThinkingFlag)!.Patch
                .GetBoolean("$.enable_thinking"u8).Should().BeFalse();
#pragma warning restore SCME0001
        }

        [Fact]
        public void TheChatTemplateKwargsDialectSendsTheFlagInsideTheTemplateArguments()
        {
#pragma warning disable SCME0001
            ThinkingOptions.Enabled(ThinkingDialect.ChatTemplateKwargs, 1)!.Patch
                .GetBoolean("$.chat_template_kwargs.enable_thinking"u8).Should().BeTrue();

            ThinkingOptions.Disabled(ThinkingDialect.ChatTemplateKwargs)!.Patch
                .GetBoolean("$.chat_template_kwargs.enable_thinking"u8).Should().BeFalse();
#pragma warning restore SCME0001
        }

        [Fact]
        public void TheNoneDialectSendsNothingEitherWay()
        {
            ThinkingOptions.Enabled(ThinkingDialect.None, 1).Should().BeNull();
            ThinkingOptions.Disabled(ThinkingDialect.None).Should().BeNull();
        }

        [Fact]
        public void TheReasoningEffortDialectHasNoOffSwitch()
        {
            ThinkingOptions.Disabled(ThinkingDialect.ReasoningEffort).Should().BeNull();
        }

        [Fact]
        public void TheFactoryReturnsNothingWhenThinkingIsOffAndNotToBeStated()
        {
            ThinkingOptions.Factory(ThinkingDialect.DeepSeek, false, 1, false).Should().BeNull();
        }

        [Fact]
        public void TheFactoryBuildsTheEnabledOrTheDisabledOptionsAsAsked()
        {
            var enabled = ThinkingOptions.Factory(ThinkingDialect.DeepSeek, true, 2, true)!(null!);
            var disabled = ThinkingOptions.Factory(ThinkingDialect.DeepSeek, false, 2, true)!(null!);

#pragma warning disable SCME0001
            ((ChatCompletionOptions)enabled!).Patch.GetString("$.thinking.type"u8).Should().Be("enabled");
            ((ChatCompletionOptions)disabled!).Patch.GetString("$.thinking.type"u8).Should().Be("disabled");
#pragma warning restore SCME0001
        }
    }
}
