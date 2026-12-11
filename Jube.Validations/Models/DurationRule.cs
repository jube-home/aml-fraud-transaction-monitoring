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

using System.Linq.Expressions;

namespace Jube.Validations.Models
{
    internal sealed class DurationRule<T>
    {
        public required string Name { get; init; }

        public required Expression<Func<T, string?>> Interval { get; init; }

        public required Expression<Func<T, int?>> Value { get; init; }

        public required string[] Letters { get; init; }

        public int Minimum { get; init; } = 1;

        public required Func<T, bool> WithinBounds { get; init; }

        public required string BoundsCode { get; init; }

        public required Func<string> BoundsMessage { get; init; }

        public required Func<string> IntervalMessage { get; init; }

        public required Func<int, int, string> ValueMessage { get; init; }
    }
}
