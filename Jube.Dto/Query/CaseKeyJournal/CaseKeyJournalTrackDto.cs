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
    [Description(
        "The transactions of a journal view in time order with their location, and the movement between them.")]
    [MessagePackObject]
    public class CaseKeyJournalTrackDto
    {
        [Description("What was asked and what was found: the key, the window and the counts.")]
        [Key(0)]
        public CaseKeyJournalTrackMetaDto Meta { get; set; } = new();

        [Description("What the movement comes to: the legs, the impossible ones and the limits applied.")]
        [Key(1)]
        public CaseKeyJournalTravelSummaryDto Summary { get; set; } = new();

        [Description("One entry per matched transaction: Id, EntityAnalysisModelInstanceEntryGuid, ReferenceDate, " +
                     "ResponseElevation, Activations, Pinned, Lane, Latitude, Longitude (null when not located), and " +
                     "the BoldLine and CellFormat highlights.")]
        [Key(2)]
        public List<Dictionary<string, object?>> Points { get; set; } = [];
    }
}
