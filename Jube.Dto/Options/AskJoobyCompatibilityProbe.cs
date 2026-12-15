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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum AskJoobyCompatibilityProbe
    {
        [Description("Endpoint Reachable")] EndpointReachable = 1,
        [Description("Streaming")] Streaming = 2,
        [Description("Tool Call Valid Json")] ToolCallValidJson = 3,
        [Description("Tool Call Streaming")] ToolCallStreaming = 4,
        [Description("Multiple Tool Calls")] MultipleToolCalls = 5,

        [Description("Tool Result Round Trip")]
        ToolResultRoundTrip = 6,
        [Description("Data Pointer Echo")] DataPointerEcho = 7,
        [Description("Thinking Off")] ThinkingOff = 8,
        [Description("Thinking On")] ThinkingOn = 9,
        [Description("Reasoning Location")] ReasoningLocation = 10,
        [Description("Tool Markup Leak")] ToolMarkupLeak = 11,
        [Description("Json Mode")] JsonMode = 12,
        [Description("Validator Format")] ValidatorFormat = 13,
        [Description("Topic Boundary Format")] TopicBoundaryFormat = 14,
        [Description("Utility Formats")] UtilityFormats = 15,
        [Description("Context Window")] ContextWindow = 16,
        [Description("Temperature Zero")] TemperatureZero = 17,
        [Description("Max Output Tokens")] MaxOutputTokens = 18,
        [Description("Chat Presentation")] ChatPresentation = 19
    }
}