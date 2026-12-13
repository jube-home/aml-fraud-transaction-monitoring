/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text.RegularExpressions;
using Jube.AskJooby.Routing.Models;

namespace Jube.AskJooby.Routing.Rules
{
    public static partial class ObservabilityRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("engine-queue-and-throughput-counters", EngineQueueAndThroughputCounters()),
            new("platform-ops", PlatformOps())
        ];

        [GeneratedRegex(
            @"\bqueues? (are |is )?building\b|\bqueue balance\b|\bkeeping up\b|\btransactions? (is|are) the engine processing\b|\bengine throughput\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex EngineQueueAndThroughputCounters();

        [GeneratedRegex(
            @"\bdatabase (is )?healthy\b|\b(postgres|patroni|etcd|redis|garnet|resp)\b|\b(errors?|warnings?) in the logs?\b|\bcontainer logs?\b|\bopen ?telemetry\b|\botlp\b|\bis the engine slow\b|\bwhy is the engine slow\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex PlatformOps();
    }
}