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

using System.Text.Json;
using Jube.AskJooby.Security.Models;
using Jube.AskJooby.Tools.Memory;

namespace Jube.AskJooby.Security
{
    public static class ToolApprovalRebuilder
    {
        public static IReadOnlyList<RebuiltApproval> Rebuild(IEnumerable<RecordedToolCall> calls)
        {
            var latest = new Dictionary<string, (RecordedToolCall Call, string ArgumentsJson)>();

            foreach (var call in calls.OrderBy(c => c.Id))
            {
                var arguments = ReviewedArguments(call);

                if (arguments is null)
                {
                    continue;
                }

                var json = ToolApprovalLedger.Canonicalise(arguments);

                latest[ToolApprovalLedger.Hash(call.ToolName, json)] = (call, json);
            }

            return
            [
                .. latest.Values
                    .Where(entry => ToolApprovalMessages.IsAwaitingApproval(entry.Call.ResultStart))
                    .Select(entry =>
                        new RebuiltApproval(entry.Call.ToolName, entry.ArgumentsJson, entry.Call.CreatedUtc))
            ];
        }

        private static IReadOnlyDictionary<string, object?>? ReviewedArguments(RecordedToolCall call)
        {
            var recorded = new Dictionary<string, object?>();

            if (!string.IsNullOrWhiteSpace(call.ArgumentsJson))
            {
                try
                {
                    using var document = JsonDocument.Parse(call.ArgumentsJson);

                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        return null;
                    }

                    foreach (var property in document.RootElement.EnumerateObject())
                    {
                        recorded[property.Name] = property.Value.Clone();
                    }
                }
                catch (JsonException)
                {
                    return null;
                }
            }

            if (call.ToolName != MemoryTool.RememberToolName)
            {
                return recorded;
            }

            var content = recorded.GetValueOrDefault("content");
            var scope = recorded.GetValueOrDefault("scope");
            var kind = recorded.GetValueOrDefault("kind");

            return MemoryTool.ReviewArguments(Text(content) ?? string.Empty, Text(scope) ?? MemoryTool.DefaultScope,
                Text(kind) ?? MemoryTool.DefaultKind);
        }

        private static string? Text(object? value)
        {
            return value is JsonElement { ValueKind: JsonValueKind.String } element ? element.GetString() : null;
        }
    }
}