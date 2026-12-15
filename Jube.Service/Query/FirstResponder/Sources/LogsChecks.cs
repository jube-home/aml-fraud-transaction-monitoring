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
    public static class LogsChecks
    {
        public const string Source = "Logs";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Logs, "logs", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("ApplicationLogEntry", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("errors", FirstResponderMeasureKind.CountWhere,
                            "\"Level\" IN ('ERROR', 'FATAL')")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Logs.ApplicationErrors", FirstResponderFamily.Logs,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The application logged errors",
                                "The number of lines a node logged at error level or worse in the window."),
                            m => m.Of("errors"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("ContainerLogEntry", "CreatedDate", ["\"ContainerName\""],
                    [
                        new FirstResponderMeasure("errors", FirstResponderMeasureKind.CountWhere,
                            "\"StreamTypeId\" = 2")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Logs.ContainerErrorLines", FirstResponderFamily.Logs,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 100, "count",
                                "A container wrote a lot to its error stream",
                                "The number of lines a container wrote to its error stream in the window."),
                            m => m.Of("errors"))
                    ])
            ], false);
        }
    }
}