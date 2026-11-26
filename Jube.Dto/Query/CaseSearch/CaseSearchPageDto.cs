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
    [Description("A page of the triage list.")]
    [MessagePackObject]
    public class CaseSearchPageDto
    {
        [Description("How many cases the search matches in all.")]
        [Key(0)]
        public long Total { get; set; }

        [Description("The page size asked for.")]
        [Key(1)]
        public int Take { get; set; }

        [Description("How many cases were skipped.")]
        [Key(2)]
        public int Skip { get; set; }

        [Description("The order applied.")]
        [Key(3)]
        public int Sort { get; set; }

        [Description("When the page was read (UTC).")]
        [Key(4)]
        public DateTimeOffset GeneratedAt { get; set; }

        [Description("The cases of the page, in order.")]
        [Key(5)]
        public List<CaseSearchRowDto> Rows { get; set; } = [];

        [Description("The extra columns the Case Workflow Filter or saved search stores, in the order it stores " +
                     "them. A column that repeats what every list already shows (the case key and its value, the " +
                     "case id, the status, the lock and who holds it) is left out. Empty when it stores none.")]
        [Key(6)]
        public List<CaseSearchColumnDto> Columns { get; set; } = [];

        [Description("True when the Case Workflow Filter or saved search stores a sort, whichever order was applied.")]
        [Key(7)]
        public bool FilterSorted { get; set; }
    }
}
