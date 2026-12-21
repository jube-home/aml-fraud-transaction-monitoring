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

namespace Jube.Dto.Repository.ProcessDryRun
{
    [MessagePackObject]
    public sealed record ProcessDryRunStepDto(
        [property: Key(0)]
        [property: Description("Position of the step on the path, from 1.")]
        int Sequence,
        [property: Key(1)]
        [property: Description("Identifier of the element in the drawing.")]
        string ElementId,
        [property: Key(2)]
        [property: Description("Label of the element.")]
        string Name,
        [property: Key(3)]
        [property: Description("The BPMN element type, such as userTask or exclusiveGateway.")]
        string Kind,
        [property: Key(4)]
        [property: Description("What happened at the step, in a sentence.")]
        string Sentence,
        [property: Key(5)]
        [property: Description("Identifier of the arrow taken to arrive at the step. Null for the first step.")]
        string? FlowId);
}