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
    using System.Collections.Generic;

    [MessagePackObject]
    public sealed record ProcessMapNodeDto(
        [property: Key(0)] [property: Description("Identifier of the node within the map, made of its kind and its key.")]
        string Id,
        [property: Key(1)]
        [property: Description("What the node stands for as an integer: 1 Model, 2 Workflow, 3 Status, 4 Form, 5 Macro, 6 Action, " +
            "7 Hook, 8 Process.")]
        int KindId,
        [property: Key(2)] [property: Description("Name of the thing the node stands for.")]
        string Name,
        [property: Key(3)]
        [property: Description("A second line for display: the definition key of a process, the event of a hook. Null when there is " +
            "none.")]
        string? Detail,
        [property: Key(4)] [property: Description("False when the hook is switched off.")]
        bool Enabled,
        [property: Key(5)] [property: Description("For a process, how many instances are running now.")]
        int Running,
        [property: Key(6)] [property: Description("For a process, how many instances started in the last 24 hours.")]
        int Runs24Hours);

    [MessagePackObject]
    public sealed record ProcessMapEdgeDto(
        [property: Key(0)] [property: Description("Identifier of the node the line leaves.")]
        string From,
        [property: Key(1)] [property: Description("Identifier of the node the line arrives at.")]
        string To,
        [property: Key(2)]
        [property: Description("What starts the process along this line, with (off) when it is switched off. Null on a line that " +
            "only shows ownership.")]
        string? Label);

    [MessagePackObject]
    public sealed record ProcessMapHostDto(
        [property: Key(0)]
        [property: Description("The kind of record that starts the process as an integer: 1 Model, 2 Workflow, 3 Status, 4 Form, " +
            "5 Macro, 6 Action, 7 Hook.")]
        int HostKindId,
        [property: Key(1)] [property: Description("Name of that record.")]
        string HostName,
        [property: Key(2)] [property: Description("Name of the Case Workflow it belongs to. Null for a Model.")]
        string? WorkflowName,
        [property: Key(3)] [property: Description("What makes it start the process: the decision of a binding or the event of a hook.")]
        string Starts,
        [property: Key(4)] [property: Description("The definition key of the process started.")]
        string ProcessKey,
        [property: Key(5)] [property: Description("False when the binding or hook is switched off.")]
        bool Enabled,
        [property: Key(6)] [property: Description("How many instances of the process are running now.")]
        int Running,
        [property: Key(7)] [property: Description("How many instances of the process started in the last 24 hours.")]
        int Runs24Hours);

    [MessagePackObject]
    public sealed record ProcessMapDto(
        [property: Key(0)] [property: Description("The models, case workflows, records, hooks and processes on the map.")]
        IReadOnlyList<ProcessMapNodeDto> Nodes,
        [property: Key(1)] [property: Description("The lines between them.")]
        IReadOnlyList<ProcessMapEdgeDto> Edges,
        [property: Key(2)] [property: Description("The same content as a table: one row per thing that starts a process.")]
        IReadOnlyList<ProcessMapHostDto> Hosts);

    [MessagePackObject]
    public sealed record ProcessCaseStateDto(
        [property: Key(0)] [property: Description("Identifier of the case.")]
        int CaseId,
        [property: Key(1)] [property: Description("How many process instances are running for the case that the caller may see.")]
        int Running,
        [property: Key(2)] [property: Description("True when one of them waits on a task the caller can take.")]
        bool WaitingOnMe);
}
