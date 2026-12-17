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

using System;

namespace Svirfd
{
    /// <summary>Where a <see cref="SvirfdClient"/> is in its life, for a host's health check, log or dashboard. Lookups work in every state but Starting (with a local-only mode), Failed, and KeyRefused with nothing loaded.</summary>
    public enum SvirfdState
    {
        /// <summary>The first load is under way, or failing and being retried (see <see cref="SvirfdClient.LastError"/> and <see cref="SvirfdClient.NextRetryAt"/>). There is no answer yet; the service API is never used instead.</summary>
        Starting,

        /// <summary>Remote mode, asked for or the only one possible (no key): every lookup is a call to the service.</summary>
        Remote,

        /// <summary>The index is in memory and following the feed (or the folder), fresh within <see cref="SvirfdOptions.StaleAfter"/>.</summary>
        LocalReady,

        /// <summary>Never set any more: Auto with a key no longer turns to the service API. Kept so code that switches on it still compiles; use <see cref="Starting"/> with <see cref="SvirfdClient.LastError"/> for a load that is failing.</summary>
        [Obsolete(
            "Auto with a key never falls back to the service API; a failing first load stays Starting, with LastError and NextRetryAt.")]
        FellBackToRemote,

        /// <summary>
        /// The feed refuses the key (401 or 403: wrong, revoked, or no feed:read grant). The service API is not used instead. Any index already
        /// loaded keeps answering, and the feed is retried with backoff; with none, <see cref="SvirfdClient.Ready"/> is false. See <see cref="SvirfdClient.LastError"/>.
        /// </summary>
        KeyRefused,

        /// <summary>The index is in memory and answering, but no contact with the feed for longer than <see cref="SvirfdOptions.StaleAfter"/>. See <see cref="SvirfdClient.Staleness"/>.</summary>
        Stale,

        /// <summary>An explicit Local or Directory mode could not start and will not by waiting (a refused key, an unusable folder). See <see cref="SvirfdClient.LastError"/>.</summary>
        Failed
    }
}