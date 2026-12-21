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
    [Description("One movement between two consecutive located transactions of a lane.")]
    [MessagePackObject]
    public class CaseKeyJournalTravelLegDto
    {
        [Description(
            "The trail the leg belongs to, a single letter; A is the key the track was asked for, and a merged key has " +
            "a letter of its own.")]
        [Key(0)]
        public string Lane { get; set; } = "A";

        [Description("Guid of the transaction the leg starts at.")]
        [Key(1)]
        public Guid FromTransaction { get; set; }

        [Description("Guid of the transaction the leg ends at.")]
        [Key(2)]
        public Guid ToTransaction { get; set; }

        [Description("When the first transaction happened (UTC).")]
        [Key(3)]
        public DateTimeOffset FromDate { get; set; }

        [Description("When the second transaction happened (UTC).")]
        [Key(4)]
        public DateTimeOffset ToDate { get; set; }

        [Description("Great-circle distance between the two locations in kilometres.")]
        [Key(5)]
        public double Kilometres { get; set; }

        [Description("Time between the two transactions in hours.")]
        [Key(6)]
        public double Hours { get; set; }

        [Description("Kilometres an hour needed to make the leg. Null when both transactions happened at the same " +
                     "instant, which no speed can explain.")]
        [Key(7)]
        public double? SpeedKmh { get; set; }

        [Description("True when the leg is at least the minimum distance and faster than the speed limit.")]
        [Key(8)]
        public bool Impossible { get; set; }
    }
}