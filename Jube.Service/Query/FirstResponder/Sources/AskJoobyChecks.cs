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

using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public static class AskJoobyChecks
    {
        public const string Source = "AskJooby";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.AskJooby, "Ask Jooby runs", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("AskJoobyRun", "CreatedDate", [],
                    [
                        new FirstResponderMeasure("turns", FirstResponderMeasureKind.Count),
                        new FirstResponderMeasure("failed", FirstResponderMeasureKind.CountWhere, "\"StatusId\" = 3"),
                        new FirstResponderMeasure("offTrack", FirstResponderMeasureKind.CountWhere,
                            "\"PeakHealthLevelId\" = 3")
                    ], "\"ParentAskJoobyRunId\" IS NULL"),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("AskJooby.FailedTurnShare", FirstResponderFamily.AskJooby,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 20, "percent",
                                "Ask Jooby runs are failing",
                                "The share of the Ask Jooby runs started in the window that failed. Evaluated only where there were at least five."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("failed"), m.Of("turns"), 5)),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("AskJooby.OffTrackTurns", FirstResponderFamily.AskJooby,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "Ask Jooby runs went off track",
                                "The number of Ask Jooby runs started in the window whose health reached off track."),
                            m => m.Of("offTrack"))
                    ])
            ], false);
        }
    }
}