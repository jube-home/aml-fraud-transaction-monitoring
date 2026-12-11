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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessTool
{
    using System.Collections.Generic;

    [MessagePackObject]
    public sealed record ProcessToolParameterDto(
        [property: Key(0)] [property: Description("Name of the input.")]
        string Name,
        [property: Key(1)] [property: Description("What the input is.")]
        string Description,
        [property: Key(2)] [property: Description("The JSON type of the input, such as string, integer or boolean.")]
        string JsonType,
        [property: Key(3)] [property: Description("True when the input must be given.")]
        bool Required,
        [property: Key(4)] [property: Description("The values the input may take. Empty when it is not limited to a list.")]
        IReadOnlyList<string> Values,
        [property: Key(5)] [property: Description("True when the input holds several lines of text.")]
        bool Multiline = false,
        [property: Key(6)] [property: Description("An example shown in the empty input. Null when there is none.")]
        string? Placeholder = null);

    [MessagePackObject]
    public sealed record ProcessToolDto(
        [property: Key(0)] [property: Description("The name a process step calls the tool by.")]
        string Name,
        [property: Key(1)] [property: Description("The group the tool is listed under.")]
        string Group,
        [property: Key(2)] [property: Description("Short title for display.")]
        string Title,
        [property: Key(3)] [property: Description("What the tool does.")]
        string Description,
        [property: Key(4)] [property: Description("What the tool does as an integer: 1 Read when the tool only reads, 2 Write when it changes data.")]
        int KindId,
        [property: Key(5)] [property: Description("The permission identifiers the process needs for the tool to run.")]
        IReadOnlyList<int> RequiredPermissions,
        [property: Key(6)] [property: Description("The inputs the tool takes.")]
        IReadOnlyList<ProcessToolParameterDto> Parameters,
        [property: Key(7)] [property: Description("What the tool returns.")]
        string Output);
}
