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

using System.Collections.Concurrent;
using Jube.AskJooby.Settings.Interfaces;

namespace Jube.AskJooby.Settings
{
    public sealed class AskJoobySettings(
        IAskJoobySettingOverrideStore store,
        IAskJoobySettingEnvironment environment,
        TimeProvider timeProvider,
        int timeToLiveSeconds = 30) : IAskJoobySettings
    {
        private readonly ConcurrentDictionary<int, (AskJoobySettingsSnapshot Snapshot, DateTimeOffset Expires)> cache =
            new();

        public async Task<AskJoobySettingsSnapshot> SnapshotAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            var now = timeProvider.GetUtcNow();

            if (cache.TryGetValue(tenantRegistryId, out var cached) && cached.Expires > now)
            {
                return cached.Snapshot;
            }

            var rows = await store.ListAsync(tenantRegistryId, token).ConfigureAwait(false);

            var snapshot = AskJoobySettingResolver.Resolve(rows, environment.Explicit);

            cache[tenantRegistryId] = (snapshot, now.AddSeconds(timeToLiveSeconds));

            return snapshot;
        }

        public void Invalidate()
        {
            cache.Clear();
        }
    }
}
