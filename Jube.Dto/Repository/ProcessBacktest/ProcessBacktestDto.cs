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

using System;
using System.Collections.Generic;
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Dto.Repository.ProcessDryRun;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessBacktest
{
    [MessagePackObject]
    public sealed record ProcessBacktestWeightDto(
        [property: Key(0)] string ElementId,
        [property: Key(1)] string Key,
        [property: Key(2)] int Weight);

    [MessagePackObject]
    public sealed record ProcessBacktestRequestDto(
        [property: Key(0)] string Content,
        [property: Key(1)] Guid? CaseWorkflowGuid,
        [property: Key(2)] Guid? CaseWorkflowStatusGuid,
        [property: Key(3)] int SampleSize,
        [property: Key(4)] DateTime? From,
        [property: Key(5)] DateTime? To,
        [property: Key(6)] IReadOnlyList<ProcessDryRunPairDto> Variables,
        [property: Key(7)] IReadOnlyList<ProcessBacktestWeightDto> Weights);

    [MessagePackObject]
    public sealed record ProcessBacktestCountDto(
        [property: Key(0)] string ElementId,
        [property: Key(1)] string Name,
        [property: Key(2)] int Count);

    [MessagePackObject]
    public sealed record ProcessBacktestBranchDto(
        [property: Key(0)] string FlowId,
        [property: Key(1)] string Name,
        [property: Key(2)] string FromElementId,
        [property: Key(3)] string FromName,
        [property: Key(4)] int Count);

    [MessagePackObject]
    public sealed record ProcessBacktestStoppedDto(
        [property: Key(0)] int CaseId,
        [property: Key(1)] string CaseKeyValue,
        [property: Key(2)] string? ElementId,
        [property: Key(3)] string Code,
        [property: Key(4)] string Message);

    [MessagePackObject]
    public sealed record ProcessBacktestResultDto(
        [property: Key(0)] bool Ran,
        [property: Key(1)] IReadOnlyList<ProcessGuardFindingDto> Findings,
        [property: Key(2)] int Sampled,
        [property: Key(3)] int Completed,
        [property: Key(4)] int Stopped,
        [property: Key(5)] IReadOnlyList<ProcessBacktestCountDto> Outcomes,
        [property: Key(6)] IReadOnlyList<ProcessBacktestBranchDto> Branches,
        [property: Key(7)] IReadOnlyList<ProcessDryRunUnreachedDto> NeverReached,
        [property: Key(8)] IReadOnlyList<ProcessBacktestStoppedDto> StoppedCases);

    [MessagePackObject]
    public sealed record ProcessBacktestStatusDto(
        [property: Key(0)] Guid Guid,
        [property: Key(1)] string Name);

    [MessagePackObject]
    public sealed record ProcessBacktestWorkflowDto(
        [property: Key(0)] Guid Guid,
        [property: Key(1)] string Name,
        [property: Key(2)] IReadOnlyList<ProcessBacktestStatusDto> Statuses);
}
