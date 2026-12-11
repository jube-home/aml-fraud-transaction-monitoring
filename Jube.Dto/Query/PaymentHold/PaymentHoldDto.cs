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
using Jube.Dto.Hold;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.PaymentHold
{
    [MessagePackObject]
    public class PaymentHoldDto
    {
        [Description("Archive row identifier, used to page: pass the last one as the cursor.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("Identifier of the archived transaction that carries the hold.")]
        [Key(1)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Description("The value of the entry key of the transaction, for example the payment reference.")]
        [Key(2)]
        public string? EntryKeyValue { get; set; }

        [Description("When the transaction took place.")]
        [Key(3)]
        public DateTimeOffset? ReferenceDate { get; set; }

        [Description("1 Held, 2 Declined, 3 Released, 4 Refused.")]
        [Key(4)]
        public int StateId { get; set; }

        [Description("The response elevation range that held or declined the transaction.")]
        [Key(5)]
        public string? RangeName { get; set; }

        [Description("The response elevation of the transaction.")]
        [Key(6)]
        public int Elevation { get; set; }

        [Description("When the hold was stamped.")]
        [Key(7)]
        public DateTimeOffset StampedDate { get; set; }

        [Description("Who released or refused, when and why; null while held or declined.")]
        [Key(8)]
        public ResponseHoldDecision? Decision { get; set; }

        [Description("The messages and hook calls made for the hold.")]
        [Key(9)]
        public List<ResponseHoldLeg> Legs { get; set; } = [];

        [Description("The approved release hook of the model that would release this payment, or null.")]
        [Key(10)]
        public string? ReleaseHookName { get; set; }

        [Description("True when refusing also calls the payment system.")]
        [Key(11)]
        public bool RefuseCallsHook { get; set; }

        [Description("The open request to release or refuse this payment outside a case, or null.")]
        [Key(12)]
        public PaymentHoldRequestDto? Request { get; set; }

        [Description("When the hold should be released or refused by, from the hold period of the range that " +
                     "held it, or null. Nothing happens by itself when it passes.")]
        [Key(13)]
        public DateTimeOffset? DueDate { get; set; }
    }
}
