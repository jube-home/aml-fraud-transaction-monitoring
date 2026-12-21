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
    public sealed record ProcessDryRunDecisionDto(
        [property: Key(0)]
        [property: Description("Identifier of the element in the drawing.")]
        string ElementId,
        [property: Key(1)]
        [property: Description("Label of the element.")]
        string Name,
        [property: Key(2)]
        [property:
            Description(
                "What is being decided as an integer: 1 Task for a person step, 2 Wait for a wait on whichever of several events happens first.")]
        int KindId,
        [property: Key(3)]
        [property: Description("The choices that could be made there.")]
        IReadOnlyList<ProcessDryRunOptionDto> Options,
        [property: Key(4)]
        [property: Description("The key of the choice the walk took.")]
        string Used);
}