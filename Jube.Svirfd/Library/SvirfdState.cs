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

namespace Svirfd
{
    /// <summary>Where a <see cref="SvirfdClient"/> is in its life, for a host's health check, log or dashboard. Lookups work in every state but Starting (with a local-only mode) and Failed.</summary>
    public enum SvirfdState
    {
        /// <summary>The first load is under way. In Auto the service answers lookups meanwhile; in an explicit Local or Directory mode there is no answer yet.</summary>
        Starting,

        /// <summary>Remote mode, asked for or the only one possible (no key): every lookup is a call to the service.</summary>
        Remote,

        /// <summary>The index is in memory and following the feed (or the folder), fresh within <see cref="SvirfdOptions.StaleAfter"/>.</summary>
        LocalReady,

        /// <summary>Auto wanted Local and could not have it (a refused, unready or unreachable feed; a key without the grant): the service answers, and Local is retried unless the key was refused. See <see cref="SvirfdClient.LastError"/>.</summary>
        FellBackToRemote,

        /// <summary>The index is in memory and answering, but no contact with the feed for longer than <see cref="SvirfdOptions.StaleAfter"/>. See <see cref="SvirfdClient.Staleness"/>.</summary>
        Stale,

        /// <summary>An explicit Local or Directory mode could not start and will not by waiting (a refused key, an unusable folder). See <see cref="SvirfdClient.LastError"/>.</summary>
        Failed
    }
}
