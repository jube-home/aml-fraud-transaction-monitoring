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
    public class ResponseHoldLeg
    {
        [Description("What was sent: 1 Email, 2 SMS, 3 Web hook, 4 Release hook, 5 Refuse hook, " +
                     "6 Email after a release or refusal, 7 SMS after a release or refusal.")]
        [Key(0)]
        public int KindId { get; set; }

        [Description("What became of it: 1 Queued, 2 Sent, 3 Failed, 4 Refused.")]
        [Key(1)]
        public int OutcomeId { get; set; }

        [Description("When the leg was recorded (UTC).")]
        [Key(2)]
        public DateTime Date { get; set; }

        [Description("Where it was sent: the address, number or URL.")]
        [Key(3)]
        public string? Destination { get; set; }

        [Description("The HTTP status answered, for a hook. Null otherwise or when there was no answer.")]
        [Key(4)]
        public int? HttpStatus { get; set; }

        [Description("A short account of the outcome, when there is one.")]
        [Key(5)]
        public string? Detail { get; set; }
    }
}