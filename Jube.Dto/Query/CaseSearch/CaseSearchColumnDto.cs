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

namespace Jube.Dto.Query.CaseSearch
{
    [Description("One extra column of the triage list: a column the Case Workflow Filter or saved search stores in " +
                 "its select, shown after the columns every list has.")]
    [MessagePackObject]
    public class CaseSearchColumnDto
    {
        [Description("The field the column shows, as the filter builder names it: a Case field such as CreatedDate " +
                     "or ClosedStatusId, or a payload field such as Payload.Amount.")]
        [Key(0)]
        public string Field { get; set; } = string.Empty;

        [Description("The name of the field to show when the caller has no label of its own for it.")]
        [Key(1)]
        public string Label { get; set; } = string.Empty;

        [Description("What the values are: 1 Text, 2 Number, 3 Date and time, 4 Yes or no (1 or 0), 5 Closed status " +
                     "(0 to 4), 6 Priority (1 to 5), 7 Diary type (1 to 4).")]
        [Key(2)]
        public int KindId { get; set; }
    }
}
