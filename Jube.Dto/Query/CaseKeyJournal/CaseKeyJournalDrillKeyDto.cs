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
    [Description("A payload field the journal can be pivoted to or merged by.")]
    [MessagePackObject]
    public class CaseKeyJournalDrillKeyDto
    {
        [Description("The payload field to use as a key.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("Text to show for the key.")]
        [Key(1)]
        public string Title { get; set; } = string.Empty;

        [Description("The data type of the field: 1 String, 2 Integer, 3 Float, 4 Date, 5 Boolean, 6 Latitude, " +
                     "7 Longitude. Numeric and date keys may be merged as a range.")]
        [Key(2)]
        public int DataTypeId { get; set; }
    }
}
