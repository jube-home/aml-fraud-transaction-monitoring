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

using Jube.AskJooby.Reasoning.Models;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

namespace Jube.AskJooby.Reasoning
{
    using StreamingChatCompletionUpdate = StreamingChatCompletionUpdate;

    public static class ReasoningDelta
    {
        public static bool TryRead(ChatResponseUpdate? update, out string reasoning)
        {
            reasoning = string.Empty;

            if (update is null)
            {
                return false;
            }

            if (update.RawRepresentation is StreamingChatCompletionUpdate raw)
            {
                var field = ReadField(raw, out var value);

                if (field != ReasoningField.None)
                {
                    reasoning = value;

                    return true;
                }
            }

            var carried = string.Concat(update.Contents.OfType<TextReasoningContent>()
                .Select(content => content.Text));

            if (carried.Length == 0)
            {
                return false;
            }

            reasoning = carried;

            return true;
        }

        public static ReasoningField Field(ChatResponseUpdate? update)
        {
            if (update is null)
            {
                return ReasoningField.None;
            }

            if (update.RawRepresentation is StreamingChatCompletionUpdate raw)
            {
                var field = ReadField(raw, out _);

                if (field != ReasoningField.None)
                {
                    return field;
                }
            }

            return update.Contents.OfType<TextReasoningContent>().Any(content => !string.IsNullOrEmpty(content.Text))
                ? ReasoningField.InlineThinkTags
                : ReasoningField.None;
        }

        private static ReasoningField ReadField(StreamingChatCompletionUpdate raw, out string value)
        {
#pragma warning disable SCME0001

            if (raw.Patch.TryGetValue("$.choices[0].delta.reasoning_content"u8, out string? content)
                && !string.IsNullOrEmpty(content))
            {
                value = content;

                return ReasoningField.ReasoningContent;
            }

            if (raw.Patch.TryGetValue("$.choices[0].delta.reasoning"u8, out string? reasoning)
                && !string.IsNullOrEmpty(reasoning))
            {
                value = reasoning;

                return ReasoningField.Reasoning;
            }
#pragma warning restore SCME0001

            value = string.Empty;

            return ReasoningField.None;
        }
    }
}
