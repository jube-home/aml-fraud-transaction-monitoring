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
using Jube.Dto.Repository.ProcessDryRun;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessBacktest
{
    [MessagePackObject]
    public sealed record ProcessBacktestRequestDto(
        [property: Key(0)]
        [property: Description("The BPMN XML of the draft to walk.")]
        string Content,
        [property: Key(1)]
        [property: Description("Guid of the Case Workflow whose cases are sampled, one the caller may open.")]
        Guid? CaseWorkflowGuid,
        [property: Key(2)]
        [property: Description("Guid of a status to limit the sample to. Any status when omitted.")]
        Guid? CaseWorkflowStatusGuid,
        [property: Key(3)]
        [property: Description("How many cases to take, the most recent first, from 1 to 500.")]
        int SampleSize,
        [property: Key(4)]
        [property: Description("Only cases created on or after this time (UTC). No lower bound when omitted.")]
        DateTime? From,
        [property: Key(5)]
        [property: Description("Only cases created on or before this time (UTC). No upper bound when omitted.")]
        DateTime? To,
        [property: Key(6)]
        [property: Description("Start variables given to every case, at most 50, beside the ones each case supplies.")]
        IReadOnlyList<ProcessDryRunPairDto> Variables,
        [property: Key(7)]
        [property: Description(
            "How the cases split between the outcomes of person steps, at most 100 entries. A step with no weight " +
            "takes its first choice.")]
        IReadOnlyList<ProcessBacktestWeightDto>? Weights);
}