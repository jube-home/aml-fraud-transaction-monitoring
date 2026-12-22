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
    [Description("A value a rule read, taken from the anchor transaction.")]
    [MessagePackObject]
    public class CaseKeyJournalActivationPathDto
    {
        [Description(
            "Where the entity the rule read comes from as an integer: 1 Payload, 2 Counter, 3 Abstraction, 4 Calculation, 5 Dictionary, 6 Sanction, 7 List.")]
        [Key(0)]
        public int GroupId { get; set; }

        [Description("Name of the field, counter, abstraction or other entity the rule read.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("The value it had on the anchor transaction.")]
        [Key(2)]
        public object? Value { get; set; }
    }
}