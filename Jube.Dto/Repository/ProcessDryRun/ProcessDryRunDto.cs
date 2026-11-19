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

using System.Collections.Generic;
using Jube.Dto.Repository.ProcessDefinition;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessDryRun
{
    [MessagePackObject]
    public sealed record ProcessDryRunPairDto(
        [property: Key(0)] string Name,
        [property: Key(1)] string Value);

    [MessagePackObject]
    public sealed record ProcessDryRunRequestDto(
        [property: Key(0)] string Content,
        [property: Key(1)] IReadOnlyList<ProcessDryRunPairDto> Variables,
        [property: Key(2)] IReadOnlyList<ProcessDryRunPairDto> Choices,
        [property: Key(3)] IReadOnlyList<ProcessDryRunPairDto> Results,
        [property: Key(4)] IReadOnlyList<string> FailingSteps);

    [MessagePackObject]
    public sealed record ProcessDryRunStepDto(
        [property: Key(0)] int Sequence,
        [property: Key(1)] string ElementId,
        [property: Key(2)] string Name,
        [property: Key(3)] string Kind,
        [property: Key(4)] string Sentence,
        [property: Key(5)] string? FlowId);

    [MessagePackObject]
    public sealed record ProcessDryRunOptionDto(
        [property: Key(0)] string Key,
        [property: Key(1)] string Label);

    [MessagePackObject]
    public sealed record ProcessDryRunDecisionDto(
        [property: Key(0)] string ElementId,
        [property: Key(1)] string Name,
        [property: Key(2)] string Kind,
        [property: Key(3)] IReadOnlyList<ProcessDryRunOptionDto> Options,
        [property: Key(4)] string Used);

    [MessagePackObject]
    public sealed record ProcessDryRunSimulatedDto(
        [property: Key(0)] string ElementId,
        [property: Key(1)] string Name,
        [property: Key(2)] string Kind,
        [property: Key(3)] string Target,
        [property: Key(4)] string Access,
        [property: Key(5)] IReadOnlyList<ProcessDryRunPairDto> Arguments,
        [property: Key(6)] string Result);

    [MessagePackObject]
    public sealed record ProcessDryRunProblemDto(
        [property: Key(0)] string? ElementId,
        [property: Key(1)] string Code,
        [property: Key(2)] string Message);

    [MessagePackObject]
    public sealed record ProcessDryRunUnreachedDto(
        [property: Key(0)] string ElementId,
        [property: Key(1)] string Name);

    [MessagePackObject]
    public sealed record ProcessDryRunResultDto(
        [property: Key(0)] bool Ran,
        [property: Key(1)] IReadOnlyList<ProcessGuardFindingDto> Findings,
        [property: Key(2)] bool Completed,
        [property: Key(3)] string? Outcome,
        [property: Key(4)] string? OutcomeElementId,
        [property: Key(5)] ProcessDryRunProblemDto? Problem,
        [property: Key(6)] IReadOnlyList<ProcessDryRunStepDto> Steps,
        [property: Key(7)] IReadOnlyList<string> FlowsTaken,
        [property: Key(8)] IReadOnlyList<ProcessDryRunPairDto> Variables,
        [property: Key(9)] IReadOnlyList<ProcessDryRunDecisionDto> Decisions,
        [property: Key(10)] IReadOnlyList<ProcessDryRunSimulatedDto> Simulated,
        [property: Key(11)] IReadOnlyList<ProcessDryRunUnreachedDto> Unreached);
}
