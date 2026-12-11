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

namespace Jube.BackgroundJobs.PlatformHold.Models
{
    internal sealed class PlatformHoldState
    {
        private readonly Dictionary<string, int> parked = new(StringComparer.Ordinal);

        public bool Held { get; set; }

        public long LastReleasedTicks { get; set; }

        public int ParkedCount { get; private set; }

        public int ParkedInRun { get; private set; }

        public TaskCompletionSource Release { get; set; } = NewRelease();

        public static TaskCompletionSource NewRelease()
        {
            return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public void Park(string name, bool withinRun)
        {
            if (withinRun)
            {
                ParkedInRun++;
            }

            parked[name] = parked.GetValueOrDefault(name) + 1;
            ParkedCount++;
        }

        public void Unpark(string name, bool withinRun)
        {
            if (!parked.TryGetValue(name, out var count))
            {
                return;
            }

            if (withinRun)
            {
                ParkedInRun--;
            }

            if (count <= 1)
            {
                parked.Remove(name);
            }
            else
            {
                parked[name] = count - 1;
            }

            ParkedCount--;
        }

        public int ParkedUnder(string name)
        {
            return parked.GetValueOrDefault(name);
        }

        public IReadOnlyList<string> ParkedNames()
        {
            return [.. parked.Keys.Order(StringComparer.Ordinal)];
        }

        public DateTime? LastReleasedUtc()
        {
            return LastReleasedTicks == 0 ? null : new DateTime(LastReleasedTicks, DateTimeKind.Utc);
        }
    }
}
