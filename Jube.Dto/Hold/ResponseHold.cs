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
    public class ResponseHold
    {
        [Description("Where the hold stands: 1 Held, 2 Declined, 3 Released, 4 Refused.")]
        [Key(0)]
        public int StateId { get; set; }

        [Description("Identifier of the Response Elevation Range that held or declined the transaction.")]
        [Key(1)]
        public int RangeId { get; set; }

        [Description("Name of that range when the transaction was processed.")]
        [Key(2)]
        public string? RangeName { get; set; }

        [Description("Lower bound of that range when the transaction was processed.")]
        [Key(3)]
        public int RangeMinimum { get; set; }

        [Description("Upper bound of that range when the transaction was processed.")]
        [Key(4)]
        public int RangeMaximum { get; set; }

        [Description("The response elevation the transaction reached.")]
        [Key(5)]
        public int Elevation { get; set; }

        [Description("When the engine held or declined the transaction (UTC).")]
        [Key(6)]
        public DateTime StampedDate { get; set; }

        [Description("The release or refusal a person made. Null until one is made.")]
        [Key(7)]
        public ResponseHoldDecision? Decision { get; set; }

        [Description("Each notification or hook call made for the hold, in the order made.")]
        [Key(8)]
        public List<ResponseHoldLeg> Legs { get; set; } = [];

        [Description("When the hold should be released or refused by (UTC), from the hold period of the range. " +
                     "Null when the range sets none. Nothing happens by itself when it passes.")]
        [Key(9)]
        public DateTime? DueDate { get; set; }
    }
}