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
using Jube.Dto.Repository.ProcessDryRun;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessBacktest
{
    [MessagePackObject]
    public sealed record ProcessBacktestResultDto(
        [property: Key(0)]
        [property:
            Description(
                "False when the guard refused the draft, in which case nothing was walked and Findings says why.")]
        bool Ran,
        [property: Key(1)]
        [property: Description("The guard's findings on the draft.")]
        IReadOnlyList<ProcessDefinitionGuardFindingDto> Findings,
        [property: Key(2)]
        [property: Description("How many cases were walked.")]
        int Sampled,
        [property: Key(3)]
        [property: Description("How many of them reached an end event.")]
        int Completed,
        [property: Key(4)]
        [property: Description("How many of them stopped before an end event.")]
        int Stopped,
        [property: Key(5)]
        [property: Description("Where the cases ended, one entry per end event reached.")]
        IReadOnlyList<ProcessBacktestCountDto> Outcomes,
        [property: Key(6)]
        [property: Description("How often each arrow leaving a gateway was taken.")]
        IReadOnlyList<ProcessBacktestBranchDto> Branches,
        [property: Key(7)]
        [property: Description("The steps no sampled case reached.")]
        IReadOnlyList<ProcessDryRunUnreachedDto> NeverReached,
        [property: Key(8)]
        [property: Description("The cases whose walk stopped, with the reason, the first 50 of them.")]
        IReadOnlyList<ProcessBacktestStoppedDto> StoppedCases);
}