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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("The Case Key Journal: the transactions for a key, with the columns of one lens. Read-only.")]
    [MessagePackObject]
    public class CaseKeyJournalDto
    {
        [Description(
            "What was asked and what was found: the key, the workflow, the lens, the window and the row counts.")]
        [Key(0)]
        public CaseKeyJournalMetaDto Meta { get; set; } = new();

        [Description("The columns of this lens, preceded by the base columns.")]
        [Key(1)]
        public List<CaseKeyJournalColumnDto> Columns { get; set; } = [];

        [Description("Which lenses have anything to show for these transactions.")]
        [Key(2)]
        public List<CaseKeyJournalLensDto> Lenses { get; set; } = [];

        [Description("Rows newest first. Each is a column name to value map, with optional 'CellFormat' and " +
                     "'BoldLine' entries carrying the conditional formatting of the payload lens.")]
        [Key(3)]
        public List<Dictionary<string, object?>> Rows { get; set; } = [];
    }
}