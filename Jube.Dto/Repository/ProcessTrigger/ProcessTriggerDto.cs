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

namespace Jube.Dto.Repository.ProcessTrigger
{
    [MessagePackObject]
    public sealed record ProcessTriggerDto(
        [property: Key(0)] [property: Description("What the trigger is as an integer: 1 Hook for a Process Hook, 2 Binding for a Process Binding.")]
        int KindId,
        [property: Key(1)] [property: Description("Identifier of the hook or binding.")]
        int Id,
        [property: Key(2)] [property: Description("Name of the hook; Binding for a binding.")]
        string Name,
        [property: Key(3)] [property: Description("What the trigger does and when, in a sentence.")]
        string Summary,
        [property: Key(4)]
        [property: Description("For a hook, the event it answers: 1 Case created, 2 Case status changed, 3 Case closed, 4 Case note " +
            "added, 5 Case form submitted, 6 Case assigned, 7 Case escalated, 8 Case checklist SLA breached, 9 " +
            "Case research recorded, 10 Case diary changed, 11 Case payment hold decided, 12 Case macro run, 13 " +
            "Case override requested, 14 Case reopened, 15 Case override decided, 16 Process task overdue, 17 " +
            "Activation rule matched. 0 for a binding.")]
        int EventKindId,
        [property: Key(5)] [property: Description("1 starts a process, 2 sends a message to a waiting process.")]
        int ModeId,
        [property: Key(6)] [property: Description("For mode 2, the message sent. Null otherwise.")]
        string? MessageName,
        [property: Key(7)]
        [property: Description("For a hook, the scope of the event it is narrowed to, such as a case workflow id. Null when it " +
            "answers every scope or for a binding.")]
        int? ScopeId,
        [property: Key(8)] [property: Description("False when the trigger is switched off.")]
        bool Enabled);

    [MessagePackObject]
    public sealed record ProcessTriggerRequestDto(
        [property: Key(0)] [property: Description("The definition key of the process the trigger is for.")]
        string? DefinitionKey,
        [property: Key(1)] [property: Description("The event to answer, by the identifiers listed for a trigger.")]
        int EventKindId,
        [property: Key(2)]
        [property: Description("The scope of the event to narrow the trigger to, such as a case workflow id. Every scope when " +
            "omitted.")]
        int? ScopeId,
        [property: Key(3)] [property: Description("1 starts a process, 2 sends a message to a waiting process.")]
        int ModeId,
        [property: Key(4)] [property: Description("For mode 2, the message to send.")]
        string? MessageName);
}
