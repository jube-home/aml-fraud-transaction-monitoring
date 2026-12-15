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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessMap
{
    [MessagePackObject]
    public sealed record ProcessMapNodeDto(
        [property: Key(0)]
        [property: Description("Identifier of the node within the map, made of its kind and its key.")]
        string Id,
        [property: Key(1)]
        [property: Description(
            "What the node stands for as an integer: 1 Model, 2 Workflow, 3 Status, 4 Form, 5 Macro, 6 Action, " +
            "7 Hook, 8 Process.")]
        int KindId,
        [property: Key(2)]
        [property: Description("Name of the thing the node stands for.")]
        string Name,
        [property: Key(3)]
        [property: Description(
            "A second line for display: the definition key of a process, the event of a hook. Null when there is " +
            "none.")]
        string? Detail,
        [property: Key(4)]
        [property: Description("False when the hook is switched off.")]
        bool Enabled,
        [property: Key(5)]
        [property: Description("For a process, how many instances are running now.")]
        int Running,
        [property: Key(6)]
        [property: Description("For a process, how many instances started in the last 24 hours.")]
        int Runs24Hours);
}