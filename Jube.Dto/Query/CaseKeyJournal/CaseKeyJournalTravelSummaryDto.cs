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
    [Description("What the movement of the track comes to.")]
    [MessagePackObject]
    public class CaseKeyJournalTravelSummaryDto
    {
        [Description("How many legs the track has.")]
        [Key(0)]
        public int Legs { get; set; }

        [Description("How many of them are impossible.")]
        [Key(1)]
        public int Impossible { get; set; }

        [Description("The speed limit applied, in kilometres an hour.")]
        [Key(2)]
        public double LimitKmh { get; set; }

        [Description("The shortest leg that could be impossible, in kilometres.")]
        [Key(3)]
        public double MinimumKilometres { get; set; }

        [Description("The fastest impossible legs, fastest first, at most five.")]
        [Key(4)]
        public List<CaseKeyJournalTravelLegDto> Worst { get; set; } = [];
    }
}
