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

namespace Jube.TaskCancellation.Models
{
    public sealed record ShutdownBudget(TimeSpan Total)
    {
        public TimeSpan EarlySignal => Shortest(TimeSpan.FromSeconds(5), Total / 6);

        public TimeSpan Requests => Total - Shortest(TimeSpan.FromSeconds(15), Total / 3);

        public TimeSpan HostStop => Requests - Shortest(TimeSpan.FromSeconds(2), Requests / 10);

        public static TimeSpan Disposal => TimeSpan.FromSeconds(5);

        private static TimeSpan Shortest(TimeSpan first, TimeSpan second)
        {
            return first < second ? first : second;
        }
    }
}
