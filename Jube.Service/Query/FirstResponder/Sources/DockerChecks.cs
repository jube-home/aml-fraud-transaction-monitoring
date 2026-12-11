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
    public static class DockerChecks
    {
        public const string Source = "Docker";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Docker, "container metrics", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("DockerContainerMetric", "CreatedDate", ["\"Name\""],
                        [
                            new FirstResponderMeasure("restarts", FirstResponderMeasureKind.Increase, "\"RestartCount\""),
                            new FirstResponderMeasure("oom", FirstResponderMeasureKind.Latest, "\"OomKilled\"::int"),
                            new FirstResponderMeasure("memory", FirstResponderMeasureKind.Maximum, "\"MemoryPercent\""),
                            new FirstResponderMeasure("pids", FirstResponderMeasureKind.Maximum, "\"PidsCurrent\""),
                            new FirstResponderMeasure("pidsLimit", FirstResponderMeasureKind.Maximum, "\"PidsLimit\""),
                            new FirstResponderMeasure("unhealthy", FirstResponderMeasureKind.Latest, "CASE WHEN \"HealthStatus\" = 'unhealthy' THEN 1 ELSE 0 END")
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Docker.ContainerRestarts", FirstResponderFamily.Docker,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "A container restarted",
                                "The number of times a container restarted in the window."),
                            m => m.Of("restarts")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Docker.ContainerOomKilled", FirstResponderFamily.Docker,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "A container was killed for memory",
                                "1 when a container had been killed for running out of memory at its last sample in the window, otherwise 0."),
                            m => m.Of("oom")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Docker.ContainerMemoryPercent", FirstResponderFamily.Docker,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 90, "percent",
                                "A container is close to its memory limit",
                                "The most memory a container used at a sample in the window as a share of its limit."),
                            m => m.Of("memory")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Docker.ContainerPidsShare", FirstResponderFamily.Docker,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 80, "percent",
                                "A container is close to its process limit",
                                "The most processes and threads a container had at a sample in the window as a share of its limit."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("pids"), m.Of("pidsLimit"), 1)),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Docker.ContainerUnhealthy", FirstResponderFamily.Docker,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "A container is unhealthy",
                                "1 when a container reported itself unhealthy at its last sample in the window, otherwise 0."),
                            m => m.Of("unhealthy"))
                    ])
            ]);
        }
    }
}
