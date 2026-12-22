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
    public sealed record ProcessDryRunSimulatedDto(
        [property: Key(0)]
        [property: Description("Identifier of the element in the drawing.")]
        string ElementId,
        [property: Key(1)]
        [property: Description("Label of the element.")]
        string Name,
        [property: Key(2)]
        [property:
            Description("What would be called as an integer: 1 Tool, 2 Notify, 3 Agent, 4 Step, 5 DecisionTable.")]
        int KindId,
        [property: Key(3)]
        [property: Description("What would be called: the tool name, the topic or the decision table.")]
        string Target,
        [property: Key(4)]
        [property:
            Description(
                "What the step does as an integer: 1 Read when it only reads, 2 Write when it changes data or sends something, 3 Unknown when the tool is not known.")]
        int AccessId,
        [property: Key(5)]
        [property: Description("The inputs it would be given, with expressions worked out from the variables so far.")]
        IReadOnlyList<ProcessDryRunPairDto> Arguments,
        [property: Key(6)]
        [property: Description("The result the walk used for it, as JSON.")]
        string Result);
}