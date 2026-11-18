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

namespace Jube.Dto.Repository.ProcessTrigger
{
    [MessagePackObject]
    public sealed record ProcessTriggerDto(
        [property: Key(0)] string Kind,
        [property: Key(1)] int Id,
        [property: Key(2)] string Name,
        [property: Key(3)] string Summary,
        [property: Key(4)] int EventKind,
        [property: Key(5)] int Mode,
        [property: Key(6)] string? MessageName,
        [property: Key(7)] int? ScopeId,
        [property: Key(8)] bool Enabled);

    [MessagePackObject]
    public sealed record ProcessTriggerRequestDto(
        [property: Key(0)] string DefinitionKey,
        [property: Key(1)] int EventKind,
        [property: Key(2)] int? ScopeId,
        [property: Key(3)] int Mode,
        [property: Key(4)] string? MessageName);
}
