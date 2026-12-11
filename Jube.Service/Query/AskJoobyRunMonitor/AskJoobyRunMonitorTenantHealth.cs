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

using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Settings.Interfaces;

namespace Jube.Service.Query.AskJoobyRunMonitor
{
    public static class AskJoobyRunMonitorTenantHealth
    {
        public static async Task<(TurnHealthThresholds? Thresholds, TurnHealthLimits? Limits)> ResolveAsync(
            IAskJoobySettings? settings, int? tenantRegistryId, CancellationToken token)
        {
            if (settings is null || tenantRegistryId is null)
            {
                return (null, null);
            }

            var snapshot = await settings.SnapshotAsync(tenantRegistryId.Value, token).ConfigureAwait(false);

            return (TurnHealthThresholdsFactory.From(snapshot),
                new TurnHealthLimits(snapshot.Int32("AskJoobyMaxModelCallsPerTurn"),
                    snapshot.Int32("AskJoobyMaxToolCallsPerTurn"), snapshot.Int32("AskJoobyMaxSearchesPerTurn"),
                    snapshot.Int32("AskJoobyMaxAgentsPerTurn"), snapshot.Int32("AskJoobyMaxSpawnDepth")));
        }
    }
}
