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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

using MessagePack;

namespace Jube.Dto.Repository.ProcessMap
{
    using System.Collections.Generic;

    [MessagePackObject]
    public sealed record ProcessMapNodeDto(
        [property: Key(0)] string Id,
        [property: Key(1)] string Kind,
        [property: Key(2)] string Name,
        [property: Key(3)] string? Detail,
        [property: Key(4)] bool Enabled,
        [property: Key(5)] int Running,
        [property: Key(6)] int Runs24Hours);

    [MessagePackObject]
    public sealed record ProcessMapEdgeDto(
        [property: Key(0)] string From,
        [property: Key(1)] string To,
        [property: Key(2)] string? Label);

    [MessagePackObject]
    public sealed record ProcessMapHostDto(
        [property: Key(0)] string HostKind,
        [property: Key(1)] string HostName,
        [property: Key(2)] string? WorkflowName,
        [property: Key(3)] string Starts,
        [property: Key(4)] string ProcessKey,
        [property: Key(5)] bool Enabled,
        [property: Key(6)] int Running,
        [property: Key(7)] int Runs24Hours);

    [MessagePackObject]
    public sealed record ProcessMapDto(
        [property: Key(0)] IReadOnlyList<ProcessMapNodeDto> Nodes,
        [property: Key(1)] IReadOnlyList<ProcessMapEdgeDto> Edges,
        [property: Key(2)] IReadOnlyList<ProcessMapHostDto> Hosts);

    [MessagePackObject]
    public sealed record ProcessCaseStateDto(
        [property: Key(0)] int CaseId,
        [property: Key(1)] int Running,
        [property: Key(2)] bool WaitingOnMe);
}
