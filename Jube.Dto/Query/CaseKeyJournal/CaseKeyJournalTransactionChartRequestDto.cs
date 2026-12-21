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
    [MessagePackObject]
    public class CaseKeyJournalTransactionChartRequestDto
    {
        [Description("The transaction the chart is drawn for.")]
        [Key(0)]
        public CaseKeyJournalTransactionRequestDto Request { get; set; } = new();

        [Description("Name of the adaptation on the transaction whose chart is drawn.")]
        [Key(1)]
        public string? Adaptation { get; set; }

        [Description(
            "Source of the adaptation as an integer, where the transaction carries the same name from more than one source: 1 Exhaustive, 2 Advanced, 3 Http; any source when omitted.")]
        [Key(2)]
        public int? SourceId { get; set; }

        [Description("True for the dark theme.")]
        [Key(3)]
        public bool Dark { get; set; }
    }
}