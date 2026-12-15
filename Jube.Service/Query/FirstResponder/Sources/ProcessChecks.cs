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
    public static class ProcessChecks
    {
        public const string Source = "Process";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Process, "processes", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("ProcessInstance", "CreatedDate", ["\"DefinitionKey\""],
                    [
                        new FirstResponderMeasure("incidents", FirstResponderMeasureKind.CountWhere,
                            "\"HasIncident\" IS TRUE")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Process.InstancesWithIncident", FirstResponderFamily.Process,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "Processes started in the window have an incident",
                                "The number of instances of a process that were started in the window and have an incident, meaning a step failed and the instance is stuck."),
                            m => m.Of("incidents"))
                    ])
            ], false);
        }
    }
}