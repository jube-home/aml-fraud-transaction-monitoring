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
    public class CaseKeyJournalContributionDto
    {
        [Description("The scale the contributions are in, as the engine recorded it.")]
        [Key(0)]
        public string? Space { get; set; }

        [Description("The attribution method, as the engine recorded it.")]
        [Key(1)]
        public string? Method { get; set; }

        [Description("True when the contributions add up exactly to the score from the base value.")]
        [Key(2)]
        public bool? Exact { get; set; }

        [Description("The value the score starts from before any input contributes.")]
        [Key(3)]
        public double? BaseValue { get; set; }

        [Description("The contributions, one per input.")]
        [Key(4)]
        public List<CaseKeyJournalContributionItemDto> Items { get; set; } = [];

        [Description("How many inputs were hidden because the caller's roles may not see them.")]
        [Key(5)]
        public int HiddenItems { get; set; }
    }
}