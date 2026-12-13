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
    public static class ThinkingOptions
    {
        private static readonly string[] deepSeekEfforts = ["low", "high", "xhigh", "max"];

        private static readonly string[] standardEfforts = ["low", "medium", "high", "high"];

        public static ChatCompletionOptions? Enabled(ThinkingDialect dialect, int? effort)
        {
            var ordinal = effort is >= 0 and < 4 ? effort.Value : 1;

            var raw = new ChatCompletionOptions();

#pragma warning disable SCME0001
            switch (dialect)
            {
                case ThinkingDialect.DeepSeek:
                    raw.Patch.Set("$.reasoning_effort"u8, deepSeekEfforts[ordinal]);
                    raw.Patch.Set("$.thinking.type"u8, "enabled");
                    break;
                case ThinkingDialect.ReasoningEffort:
                    raw.Patch.Set("$.reasoning_effort"u8, standardEfforts[ordinal]);
                    break;
                case ThinkingDialect.OpenRouterReasoning:
                    raw.Patch.Set("$.reasoning.enabled"u8, true);
                    raw.Patch.Set("$.reasoning.effort"u8, standardEfforts[ordinal]);
                    break;
                case ThinkingDialect.EnableThinkingFlag:
                    raw.Patch.Set("$.enable_thinking"u8, true);
                    break;
                case ThinkingDialect.ChatTemplateKwargs:
                    raw.Patch.Set("$.chat_template_kwargs.enable_thinking"u8, true);
                    break;
                case ThinkingDialect.None:
                default:
                    return null;
            }
#pragma warning restore SCME0001

            return raw;
        }

        public static ChatCompletionOptions? Disabled(ThinkingDialect dialect)
        {
            var raw = new ChatCompletionOptions();

#pragma warning disable SCME0001
            switch (dialect)
            {
                case ThinkingDialect.DeepSeek:
                    raw.Patch.Set("$.thinking.type"u8, "disabled");
                    break;
                case ThinkingDialect.OpenRouterReasoning:
                    raw.Patch.Set("$.reasoning.enabled"u8, false);
                    break;
                case ThinkingDialect.EnableThinkingFlag:
                    raw.Patch.Set("$.enable_thinking"u8, false);
                    break;
                case ThinkingDialect.ChatTemplateKwargs:
                    raw.Patch.Set("$.chat_template_kwargs.enable_thinking"u8, false);
                    break;
                case ThinkingDialect.None:
                case ThinkingDialect.ReasoningEffort:
                default:
                    return null;
            }
#pragma warning restore SCME0001

            return raw;
        }

        public static Func<IChatClient, object?>? Factory(ThinkingDialect dialect, bool enabled, int? effort,
            bool disableExplicitly)
        {
            if (enabled)
            {
                return _ => Enabled(dialect, effort);
            }

            return disableExplicitly ? _ => Disabled(dialect) : null;
        }
    }
}