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

namespace Jube.Dto.Hold
{
    [MessagePackObject]
    public class ResponseHoldDecision
    {
        [Description("The user who decided.")]
        [Key(0)]
        public string? Actor { get; set; }

        [Description("When the decision was made (UTC).")]
        [Key(1)]
        public DateTime Date { get; set; }

        [Description("The reason the user gave.")]
        [Key(2)]
        public string? Reason { get; set; }

        [Description("Identifier of the Release Hook that was called. Null when none was.")]
        [Key(3)]
        public int? ReleaseHookId { get; set; }

        [Description("Name of that Release Hook when it was called.")]
        [Key(4)]
        public string? ReleaseHookName { get; set; }

        [Description("The HTTP status the hook answered with. Null when no hook was called or it gave no answer.")]
        [Key(5)]
        public int? HttpStatus { get; set; }

        [Description("Where it was decided: 1 on a case, 2 on the held payments of the model.")]
        [Key(6)]
        public int? OriginId { get; set; }

        [Description("Identifier of the approved request, for a decision made outside a case.")]
        [Key(7)]
        public int? RequestId { get; set; }

        [Description("The users who approved the request. Null for a decision made on a case.")]
        [Key(8)]
        public List<string>? Approvers { get; set; }

        [Description("Identifier of the case the decision was made on. Null when made outside a case.")]
        [Key(9)]
        public int? CaseId { get; set; }
    }
}