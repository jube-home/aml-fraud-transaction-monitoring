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
    public sealed record ProcessMapHostDto(
        [property: Key(0)]
        [property: Description(
            "The kind of record that starts the process as an integer: 1 Model, 2 Workflow, 3 Status, 4 Form, " +
            "5 Macro, 6 Action, 7 Hook.")]
        int HostKindId,
        [property: Key(1)]
        [property: Description("Name of that record.")]
        string HostName,
        [property: Key(2)]
        [property: Description("Name of the Case Workflow it belongs to. Null for a Model.")]
        string? WorkflowName,
        [property: Key(3)]
        [property: Description("What makes it start the process: the decision of a binding or the event of a hook.")]
        string Starts,
        [property: Key(4)]
        [property: Description("The definition key of the process started.")]
        string ProcessKey,
        [property: Key(5)]
        [property: Description("False when the binding or hook is switched off.")]
        bool Enabled,
        [property: Key(6)]
        [property: Description("How many instances of the process are running now.")]
        int Running,
        [property: Key(7)]
        [property: Description("How many instances of the process started in the last 24 hours.")]
        int Runs24Hours);
}