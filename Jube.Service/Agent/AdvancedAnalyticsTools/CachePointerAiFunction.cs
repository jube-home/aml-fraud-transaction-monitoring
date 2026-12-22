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

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Jube.Service.Agent.AdvancedAnalyticsTools.ModelEvaluation.Interfaces;
using Microsoft.Extensions.AI;

namespace Jube.Service.Agent.AdvancedAnalyticsTools
{
    public sealed class CachePointerAiFunction(
        AIFunction inner,
        IAdvancedAnalyticsTrainingDataPointerReader pointerReader) : AIFunction
    {
        private const string PointerHelp =
            " Rather than inline rows, give the cachePointer of prepared training data and leave inputs and labels " +
            "out, so no row passes through the conversation.";

        public override string Name => inner.Name;
        public override string Description => inner.Description + PointerHelp;
        public override JsonElement JsonSchema { get; } = WithPointer(inner.JsonSchema);
        public override JsonElement? ReturnJsonSchema => inner.ReturnJsonSchema;
        public override IReadOnlyDictionary<string, object?> AdditionalProperties => inner.AdditionalProperties;
        public override JsonSerializerOptions JsonSerializerOptions => inner.JsonSerializerOptions;

        protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments,
            CancellationToken cancellationToken)
        {
            var pointerText = arguments.TryGetValue("cachePointer", out var given) ? given?.ToString() : null;

            if (string.IsNullOrWhiteSpace(pointerText))
            {
                return await inner.InvokeAsync(arguments, cancellationToken).ConfigureAwait(false);
            }

            if (!Guid.TryParse(pointerText, out var pointer))
            {
                throw new ArgumentException("The cachePointer is not a cache pointer.", nameof(arguments));
            }

            if (arguments.GetValueOrDefault("inputs") is not null || arguments.GetValueOrDefault("labels") is not null)
            {
                throw new ArgumentException("Give either inline inputs and labels or a cachePointer, not both.",
                    nameof(arguments));
            }

            var names = JsonSerializer.SerializeToElement(arguments.GetValueOrDefault("variableNames"),
                JsonSerializerOptions);

            if (names.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("Give the variableNames of the prepared data, in order.",
                    nameof(arguments));
            }

            var labelColumn = -1;

            if (arguments.GetValueOrDefault("labelColumn")?.ToString() is { Length: > 0 } labelText
                && !int.TryParse(labelText, NumberStyles.Integer, CultureInfo.InvariantCulture, out labelColumn))
            {
                throw new ArgumentException("The labelColumn is the zero based index of a column, not a name.",
                    nameof(arguments));
            }

            var (inputs, labels) = await pointerReader.ResolveAsync(pointer, labelColumn, names.GetArrayLength(),
                cancellationToken).ConfigureAwait(false);

            var resolved = new AIFunctionArguments(new Dictionary<string, object?>(arguments))
            {
                Services = arguments.Services,
                Context = arguments.Context,
                ["inputs"] = inputs,
                ["labels"] = labels
            };
            resolved.Remove("cachePointer");
            resolved.Remove("labelColumn");

            return await inner.InvokeAsync(resolved, cancellationToken).ConfigureAwait(false);
        }

        private static JsonElement WithPointer(JsonElement schema)
        {
            var node = JsonNode.Parse(schema.GetRawText())!.AsObject();
            var properties = node["properties"]!.AsObject();

            properties["cachePointer"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Pointer to prepared training data in the Advanced Analytics cache."
            };
            properties["labelColumn"] = new JsonObject
            {
                ["type"] = "integer",
                ["description"] = "Zero based index of the label column. Default is the last column."
            };

            if (node["required"] is JsonArray required)
            {
                node["required"] = new JsonArray([
                    .. required.Select(name => name!.GetValue<string>())
                        .Where(name => name is not ("inputs" or "labels"))
                        .Select(JsonNode? (name) => JsonValue.Create(name))
                ]);
            }

            return JsonSerializer.SerializeToElement(node);
        }
    }
}