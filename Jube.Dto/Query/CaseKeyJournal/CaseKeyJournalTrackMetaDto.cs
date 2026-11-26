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
    [Description("What was asked and what was found.")]
    [MessagePackObject]
    public class CaseKeyJournalTrackMetaDto
    {
        [Description("The payload field the track was drawn for, such as AccountId.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("The value of that field.")]
        [Key(1)]
        public string Value { get; set; } = string.Empty;

        [Description("Start of the window read (UTC).")]
        [Key(2)]
        public DateTimeOffset From { get; set; }

        [Description("End of the window read (UTC).")]
        [Key(3)]
        public DateTimeOffset To { get; set; }

        [Description("Transactions of the view read, before the filter.")]
        [Key(4)]
        public int Total { get; set; }

        [Description("Transactions that passed the filter.")]
        [Key(5)]
        public int Matched { get; set; }

        [Description("Matched transactions that have a usable location.")]
        [Key(6)]
        public int Located { get; set; }

        [Description("Matched transactions with no usable location, which are not drawn.")]
        [Key(7)]
        public int Unlocated { get; set; }

        [Description("The most points a track returns.")]
        [Key(8)]
        public int Limit { get; set; }

        [Description("True when the view had more transactions than could be read, so the oldest are left out.")]
        [Key(9)]
        public bool Truncated { get; set; }

        [Description("The payload columns holding latitude and longitude, or null when the caller cannot see both.")]
        [Key(10)]
        public CaseKeyJournalLocationDto? Location { get; set; }
    }
}
