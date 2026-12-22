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
    [Description("An identifier on the transaction the journal can be pivoted to.")]
    [MessagePackObject]
    public class CaseKeyJournalTransactionKeyDto
    {
        [Description("Name of the identifier.")]
        [Key(0)]
        public string Name { get; set; } = string.Empty;

        [Description("Its value on the transaction.")]
        [Key(1)]
        public string? Value { get; set; }

        [Description("True when the field is set as a drill field.")]
        [Key(2)]
        public bool Drill { get; set; }

        [Description("The payload field to pivot the journal on, such as 'Device', or empty when the identifier " +
                     "does not come straight from the payload and cannot be pivoted to.")]
        [Key(3)]
        public string? PayloadKey { get; set; }

        [Description("The data type of the field behind the identifier: 1 String, 2 Integer, 3 Float, 4 Date, " +
                     "5 Boolean, 6 Latitude, 7 Longitude. Numeric and date keys may be merged as a range.")]
        [Key(4)]
        public int DataTypeId { get; set; }
    }
}