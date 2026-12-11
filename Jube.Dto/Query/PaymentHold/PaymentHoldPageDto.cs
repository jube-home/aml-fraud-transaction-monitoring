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

namespace Jube.Dto.Query.PaymentHold
{
    [MessagePackObject]
    public class PaymentHoldPageDto
    {
        [Description("Holds of the model, oldest transaction first, no more than the limit.")]
        [Key(0)]
        public List<PaymentHoldDto> Rows { get; set; } = [];

        [Description("Pass as the cursor to read later holds; null when the limit did not cut the list.")]
        [Key(1)]
        public long? NextCursor { get; set; }

        [Description("True when the caller may request a release or refusal.")]
        [Key(2)]
        public bool CanRequest { get; set; }

        [Description("The response elevation ranges of the model, to filter by.")]
        [Key(3)]
        public List<PaymentHoldRangeDto> Ranges { get; set; } = [];
    }
}
