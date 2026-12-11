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
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Reasoning.Models;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public static class ProbeSupport
    {
        public static ChatOptions Options(ProbeContext context, IEnumerable<AITool>? tools = null,
            bool? thinking = null, int? maxOutputTokens = null, float? temperature = null,
            ChatResponseFormat? format = null, ThinkingDialect? dialect = null, bool useProfileTemperature = true)
        {
            var enabled = thinking ?? context.EnableThinking;
            var chosenDialect = dialect ?? context.ThinkingDialect;

            var options = new ChatOptions
            {
                ModelId = context.Model,
                MaxOutputTokens = maxOutputTokens ?? context.MaxOutputTokens ?? context.PlatformMaxOutputTokens,
                Temperature = temperature ?? (useProfileTemperature && context.Temperature is { } t ? (float)t : null),
                ResponseFormat = format,
                RawRepresentationFactory = ThinkingOptions.Factory(chosenDialect, enabled, context.ThinkingEffort, true)
            };

            if (tools is not null)
            {
                options.Tools = [.. tools];
                options.ToolMode = ChatToolMode.Auto;
            }

            return options;
        }

        public static async Task<ChatResponse> SendAsync(ProbeContext context, IList<ChatMessage> messages,
            ChatOptions options, CancellationToken token)
        {
            using var limit = Limit(context, token);

            var response = await context.Client.GetResponseAsync(messages, options, limit.Token).ConfigureAwait(false);

            Count(context, response.Usage);

            return response;
        }

        public static async Task<StreamedReply> StreamAsync(ProbeContext context, IList<ChatMessage> messages,
            ChatOptions options, CancellationToken token)
        {
            using var limit = Limit(context, token);

            var text = new StringBuilder();
            var reasoning = new StringBuilder();
            var calls = new List<FunctionCallContent>();
            var splitter = new InlineThinkSplitter();
            var deltas = 0;
            UsageDetails? usage = null;
            ChatFinishReason? finish = null;
            var field = ReasoningField.None;

            await foreach (var update in context.Client.GetStreamingResponseAsync(messages, options, limit.Token)
                               .ConfigureAwait(false))
            {
                var seen = ReasoningDelta.Field(update);

                if (seen is ReasoningField.ReasoningContent or ReasoningField.Reasoning)
                {
                    field = seen;
                }

                if (ReasoningDelta.TryRead(update, out var reasoningDelta))
                {
                    reasoning.Append(reasoningDelta);
                }

                foreach (var content in update.Contents)
                {
                    switch (content)
                    {
                        case TextContent { Text.Length: > 0 } piece:
                            deltas++;

                            var (visible, hidden) = splitter.Feed(piece.Text);
                            text.Append(visible);

                            if (hidden.Length > 0)
                            {
                                reasoning.Append(hidden);
                                field = field == ReasoningField.None ? ReasoningField.InlineThinkTags : field;
                            }

                            break;
                        case FunctionCallContent call:
                            calls.Add(call);

                            break;
                        case UsageContent usageContent:
                            usage = usageContent.Details;

                            break;
                    }
                }

                finish = update.FinishReason ?? finish;
            }

            var (tailVisible, tailHidden) = splitter.Finish();
            text.Append(tailVisible);
            reasoning.Append(tailHidden);

            Count(context, usage);

            return new StreamedReply(text.ToString(), reasoning.ToString(), deltas, calls, usage, finish, field);
        }

        public static IList<ChatMessage> User(string text)
        {
            return [new ChatMessage(ChatRole.User, text)];
        }

        public static void Count(ProbeContext context, UsageDetails? usage)
        {
            if (usage is not null)
            {
                context.Tokens.Add(usage.InputTokenCount ?? 0, usage.OutputTokenCount ?? 0);
            }
        }

        public static IReadOnlyList<(AIFunctionDeclaration Tool, IReadOnlyList<string> Required)> WithRequired(
            IReadOnlyList<AITool> toolbox, int minimum)
        {
            return
            [
                .. toolbox.OfType<AIFunctionDeclaration>()
                    .Select(s => (Tool: s, Required: (IReadOnlyList<string>)RequiredOf(s)))
                    .Where(w => w.Required.Count >= minimum)
            ];
        }

        public static List<string> RequiredOf(AIFunctionDeclaration tool)
        {
            return tool.JsonSchema.TryGetProperty("required", out var required)
                   && required.ValueKind == System.Text.Json.JsonValueKind.Array
                ? [.. required.EnumerateArray().Select(s => s.GetString() ?? string.Empty)]
                : [];
        }

        public static string SampleArguments(AIFunctionDeclaration tool, out Dictionary<string, object> values)
        {
            values = new Dictionary<string, object>(StringComparer.Ordinal);

            if (tool.JsonSchema.TryGetProperty("properties", out var properties))
            {
                foreach (var name in RequiredOf(tool))
                {
                    if (!properties.TryGetProperty(name, out var property))
                    {
                        continue;
                    }

                    var type = property.TryGetProperty("type", out var typeElement) ? typeElement.ToString() : "string";

                    values[name] = type switch
                    {
                        "integer" or "number" => 7,
                        "boolean" => true,
                        "array" => new[] { "probe" },
                        "object" => new Dictionary<string, string>(),
                        _ => name.Contains("guid", StringComparison.OrdinalIgnoreCase)
                            ? "6f1d3c52-8a4e-4c1b-9d27-5b0a7e41c3aa"
                            : "probe-" + name
                    };
                }
            }

            return System.Text.Json.JsonSerializer.Serialize(values);
        }

        public static bool ArgumentsCarry(FunctionCallContent call, IReadOnlyList<string> required)
        {
            return call.Arguments is { } arguments && required.All(arguments.ContainsKey);
        }

        private static CancellationTokenSource Limit(ProbeContext context, CancellationToken token)
        {
            var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(context.Limits.ProbeTimeoutSeconds));

            return limit;
        }
    }
}
