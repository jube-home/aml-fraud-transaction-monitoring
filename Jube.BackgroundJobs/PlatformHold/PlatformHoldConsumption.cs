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

namespace Jube.BackgroundJobs.PlatformHold
{
    public sealed class PlatformHoldConsumption(Action consume, Action cancel, Action<Exception> onError)
    {
        private readonly Lock sync = new();
        private bool consuming;
        private bool started;
        private bool stopped;

        public bool Consuming
        {
            get
            {
                lock (sync)
                {
                    return consuming;
                }
            }
        }

        public void Start()
        {
            lock (sync)
            {
                if (started || stopped)
                {
                    return;
                }

                started = true;
                PlatformHoldGate.Changed += OnChanged;

                ReconcileLocked(true);
            }
        }

        public void Reconcile()
        {
            lock (sync)
            {
                ReconcileLocked(false);
            }
        }

        public void Stop()
        {
            lock (sync)
            {
                if (stopped)
                {
                    return;
                }

                stopped = true;
                PlatformHoldGate.Changed -= OnChanged;

                if (!consuming)
                {
                    return;
                }

                consuming = false;

                try
                {
                    cancel();
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    onError(ex);
                }
            }
        }

        private void OnChanged(bool held)
        {
            ThreadPool.QueueUserWorkItem(_ => Reconcile());
        }

        private void ReconcileLocked(bool throwOnFailure)
        {
            if (!started || stopped)
            {
                return;
            }

            var shouldConsume = !PlatformHoldGate.IsHeld();

            if (shouldConsume == consuming)
            {
                return;
            }

            try
            {
                if (shouldConsume)
                {
                    consume();
                }
                else
                {
                    cancel();
                }

                consuming = shouldConsume;
            }
            catch (Exception ex)
            {
                if (throwOnFailure)
                {
                    throw;
                }

                onError(ex);
            }
        }
    }
}