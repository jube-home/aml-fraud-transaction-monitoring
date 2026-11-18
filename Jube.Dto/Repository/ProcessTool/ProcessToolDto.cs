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
        [property: Key(0)] string Name,
        [property: Key(1)] string Description,
        [property: Key(2)] string JsonType,
        [property: Key(3)] bool Required,
        [property: Key(4)] IReadOnlyList<string> Values);

    [MessagePackObject]
    public sealed record ProcessToolDto(
        [property: Key(0)] string Name,
        [property: Key(1)] string Group,
        [property: Key(2)] string Title,
        [property: Key(3)] string Description,
        [property: Key(4)] string Kind,
        [property: Key(5)] IReadOnlyList<int> RequiredPermissions,
        [property: Key(6)] IReadOnlyList<ProcessToolParameterDto> Parameters,
        [property: Key(7)] string Output);
}
