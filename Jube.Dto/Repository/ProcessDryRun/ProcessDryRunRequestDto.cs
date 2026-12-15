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
    public sealed record ProcessDryRunRequestDto(
        [property: Key(0)]
        [property: Description("The BPMN XML of the draft to walk.")]
        string Content,
        [property: Key(1)]
        [property: Description(
            "The start variables, at most 50: true and false are booleans, numbers are numbers, anything else is " +
            "text.")]
        IReadOnlyList<ProcessDryRunPairDto> Variables,
        [property: Key(2)]
        [property: Description(
            "The choice to take at a person step or a wait, by element identifier, at most 200. The first choice " +
            "is taken where none is given.")]
        IReadOnlyList<ProcessDryRunPairDto> Choices,
        [property: Key(3)]
        [property: Description(
            "The result a tool, agent or decision table step should return, as JSON by element identifier, at " +
            "most 100. The default is an empty object.")]
        IReadOnlyList<ProcessDryRunPairDto> Results,
        [property: Key(4)]
        [property: Description("Identifiers of the steps that should fail, so that their error path is taken.")]
        IReadOnlyList<string> FailingSteps);
}