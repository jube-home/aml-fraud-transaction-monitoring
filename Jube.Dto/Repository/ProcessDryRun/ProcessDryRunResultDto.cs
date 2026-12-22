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
using Jube.Dto.Repository.ProcessDefinition;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessDryRun
{
    [MessagePackObject]
    public sealed record ProcessDryRunResultDto(
        [property: Key(0)]
        [property:
            Description(
                "False when the guard refused the draft, in which case nothing was walked and Findings says why.")]
        bool Ran,
        [property: Key(1)]
        [property: Description("The guard's findings on the draft.")]
        IReadOnlyList<ProcessDefinitionGuardFindingDto> Findings,
        [property: Key(2)]
        [property: Description("True when the walk reached an end event.")]
        bool Completed,
        [property: Key(3)]
        [property: Description("Label of the end event reached. Null when the walk stopped first.")]
        string? Outcome,
        [property: Key(4)]
        [property: Description("Identifier of the end event reached. Null when the walk stopped first.")]
        string? OutcomeElementId,
        [property: Key(5)]
        [property: Description("Why the walk stopped before an end event. Null when it completed.")]
        ProcessDryRunProblemDto? Problem,
        [property: Key(6)]
        [property: Description("The steps on the path, in the order walked, each as a sentence.")]
        IReadOnlyList<ProcessDryRunStepDto> Steps,
        [property: Key(7)]
        [property: Description("Identifiers of the arrows taken, for drawing the path.")]
        IReadOnlyList<string> FlowsTaken,
        [property: Key(8)]
        [property: Description("The variables as they stood when the walk ended.")]
        IReadOnlyList<ProcessDryRunPairDto> Variables,
        [property: Key(9)]
        [property: Description("The places on the path where a choice was made, with the choices and the one taken.")]
        IReadOnlyList<ProcessDryRunDecisionDto> Decisions,
        [property: Key(10)]
        [property: Description(
            "The tools, notices, agents and decision tables the path reached, which were not run, with the inputs " +
            "each would be given.")]
        IReadOnlyList<ProcessDryRunSimulatedDto> Simulated,
        [property: Key(11)]
        [property: Description("The steps the walk did not reach.")]
        IReadOnlyList<ProcessDryRunUnreachedDto> Unreached);
}