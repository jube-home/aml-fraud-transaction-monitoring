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
using System.ClientModel.Primitives;
using FluentAssertions;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Reasoning.Models;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class ReasoningDeltaTests
    {
        private static ChatResponseUpdate Update(string? reasoningContent, string? reasoning)
        {
            var fields = new System.Collections.Generic.List<string>();

            if (reasoningContent is not null)
            {
                fields.Add($"\"reasoning_content\":\"{reasoningContent}\"");
            }

            if (reasoning is not null)
            {
                fields.Add($"\"reasoning\":\"{reasoning}\"");
            }

            var json = "{\"id\":\"c1\",\"object\":\"chat.completion.chunk\",\"created\":1,\"model\":\"m\","
                       + "\"choices\":[{\"index\":0,\"delta\":{" + string.Join(",", fields)
                       + "},\"finish_reason\":null}]}";

            var raw = ModelReaderWriter.Read<StreamingChatCompletionUpdate>(BinaryData.FromString(json));

            return new ChatResponseUpdate(ChatRole.Assistant, (string?)null) { RawRepresentation = raw };
        }

        [Fact]
        public void ReasoningContentIsRead()
        {
            ReasoningDelta.TryRead(Update("thinking", null), out var text).Should().BeTrue();
            text.Should().Be("thinking");
            ReasoningDelta.Field(Update("thinking", null)).Should().Be(ReasoningField.ReasoningContent);
        }

        [Fact]
        public void TheReasoningFieldIsReadWhenReasoningContentIsAbsent()
        {
            ReasoningDelta.TryRead(Update(null, "thinking"), out var text).Should().BeTrue();
            text.Should().Be("thinking");
            ReasoningDelta.Field(Update(null, "thinking")).Should().Be(ReasoningField.Reasoning);
        }

        [Fact]
        public void ReasoningContentWinsWhenBothArePresent()
        {
            ReasoningDelta.TryRead(Update("first", "second"), out var text).Should().BeTrue();
            text.Should().Be("first");
        }

        [Fact]
        public void NeitherFieldMeansNoReasoning()
        {
            ReasoningDelta.TryRead(Update(null, null), out var text).Should().BeFalse();
            text.Should().BeEmpty();
            ReasoningDelta.Field(Update(null, null)).Should().Be(ReasoningField.None);
            ReasoningDelta.TryRead(null, out _).Should().BeFalse();
            ReasoningDelta.Field(null).Should().Be(ReasoningField.None);
        }

        [Fact]
        public void EmptyReasoningIsNotReasoning()
        {
            ReasoningDelta.TryRead(Update("", ""), out _).Should().BeFalse();
        }

        [Fact]
        public void ReasoningSurfacedAsContentByTheInlineSplitterIsRead()
        {
            var update = new ChatResponseUpdate(ChatRole.Assistant, [new TextReasoningContent("inline")]);

            ReasoningDelta.TryRead(update, out var text).Should().BeTrue();
            text.Should().Be("inline");
            ReasoningDelta.Field(update).Should().Be(ReasoningField.InlineThinkTags);
        }
    }
}
