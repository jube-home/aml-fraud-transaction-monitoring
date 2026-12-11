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
using System.Threading;

namespace Svirfd.Store
{
    /// <summary>Holds the current snapshot. Readers never block; writers swap the reference and announce the swap.</summary>
    public sealed class IndexStore
    {
        private Snapshot? current;
        public Snapshot? Current => Volatile.Read(ref current);
        public bool Ready => current is not null;

        /// <summary>Raised after every swap with the previous and the new snapshot; the CSV export and the feed listen.</summary>
        public event Action<Snapshot?, Snapshot>? Changed;

        /// <summary>Raised with the delta that produced the swap when there was one, so the feed can publish exactly that.</summary>
        public event Action<SnapshotDelta>? DeltaApplied;

        public void Set(Snapshot snapshot, SnapshotDelta? delta = null)
        {
            var previous = Volatile.Read(ref current);
            Volatile.Write(ref current, snapshot);
            Changed?.Invoke(previous, snapshot);
            if (delta is not null)
            {
                DeltaApplied?.Invoke(delta);
            }
        }
    }
}