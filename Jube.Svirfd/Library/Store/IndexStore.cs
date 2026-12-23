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
using System.Threading.Tasks;
using Svirfd.AddressType;

namespace Svirfd.Store
{
    /// <summary>Holds the current snapshot. Readers never block; writers swap the reference and announce the swap.</summary>
    public sealed class IndexStore(TimeProvider? clock = null)
    {
        private readonly TimeProvider time = clock ?? TimeProvider.System;
        private Snapshot? current;
        private int rebuilding;
        public Snapshot? Current => Volatile.Read(ref current);
        public bool Ready => current is not null;

        /// <summary>The background rebuild of the address-type model, when one has been started: for tests, which wait on it.</summary>
        internal Task? Rebuild { get; private set; }

        /// <summary>Raised after every swap with the previous and the new snapshot; the CSV export and the feed listen.</summary>
        public event Action<Snapshot?, Snapshot>? Changed;

        /// <summary>Raised with the delta that produced the swap when there was one, so the feed can publish exactly that.</summary>
        public event Action<SnapshotDelta>? DeltaApplied;

        public void Set(Snapshot snapshot, SnapshotDelta? delta = null)
        {
            // Every snapshot the service or a package serves passes through here, from the database, the feed or a delta, so this is the one
            // place the address-type model is made. A full snapshot has none and gets one before the swap, on this thread, never a lookup's;
            // a delta carries the last one over and is rebuilt behind the swap once it is a day old.
            snapshot.AddressType ??= AddressTypeModel.Build(snapshot, time.GetUtcNow().UtcDateTime);

            var previous = Volatile.Read(ref current);
            Volatile.Write(ref current, snapshot);
            RebuildIfOld(snapshot);
            Changed?.Invoke(previous, snapshot);
            if (delta is not null)
            {
                DeltaApplied?.Invoke(delta);
            }
        }

        private void RebuildIfOld(Snapshot snapshot)
        {
            var model = snapshot.AddressType!;
            var now = time.GetUtcNow().UtcDateTime;
            if (now - model.BuiltAt < AddressTypeWeights.MaxModelAge ||
                Interlocked.CompareExchange(ref rebuilding, 1, 0) != 0)
            {
                return;
            }

            Rebuild = Task.Run(() =>
            {
                try
                {
                    var fresh = AddressTypeModel.Build(snapshot, now);
                    snapshot.AddressType = fresh;
                    // The snapshot may have been replaced by a delta while this ran; that one carried the old model, so it gets the new.
                    if (Current is { } latest && ReferenceEquals(latest.AddressType, model))
                    {
                        latest.AddressType = fresh;
                    }
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    // The old model stays and the next delta tries again: a failed rebuild must not stop the index being served.
                }
                finally
                {
                    Volatile.Write(ref rebuilding, 0);
                }
            });
        }
    }
}