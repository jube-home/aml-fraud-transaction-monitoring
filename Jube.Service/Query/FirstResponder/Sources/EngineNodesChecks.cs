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
    public static class EngineNodesChecks
    {
        public const string Source = "EngineNodes";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.EngineNodes, "engine nodes", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("EntityAnalysisModelSynchronisationNodeStatusEntry", "HeartbeatDate",
                        ["\"Instance\""],
                        [
                            new FirstResponderMeasure("age", FirstResponderMeasureKind.AgeSeconds, "\"HeartbeatDate\"")
                        ], "\"Deleted\" IS NULL OR \"Deleted\" = 0", false),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("EngineNodes.HeartbeatAgeSeconds", FirstResponderFamily.EngineNodes,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 120, "seconds",
                                "An engine node has stopped reporting",
                                "The seconds since an engine node last reported that it was alive. Two minutes is the platform's own tolerance for calling a node live. Evaluated only for a window that ends now, and only for nodes heard from within the last hour."),
                            m => m.Of("age") is <= 3600 ? m.Of("age") : null)
                    ], true),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("EntityAnalysisModelSynchronisationError", "CreatedDate", [],
                    [
                        new FirstResponderMeasure("errors", FirstResponderMeasureKind.Count)
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("EngineNodes.SynchronisationErrors",
                                FirstResponderFamily.EngineNodes,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "Model synchronisation recorded errors",
                                "The number of errors recorded while engine nodes were loading or compiling model configuration in the window."),
                            m => m.Of("errors"))
                    ])
            ], false);
        }
    }
}