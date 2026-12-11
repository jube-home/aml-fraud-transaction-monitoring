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
using Jube.Dto.Hold;
using Jube.Dto.Options;

namespace Jube.Data.Helpers
{
    public static class HoldDueDate
    {
        public const int MaximumPeriodHours = 8760;

        public static DateTime? From(DateTime stampedDate, int? periodHours)
        {
            return periodHours is > 0 and <= MaximumPeriodHours ? stampedDate.AddHours(periodHours.Value) : null;
        }

        public static bool IsOverdue(ResponseHold hold, DateTime now)
        {
            return hold.StateId == (int)ResponseHoldState.Held && hold.DueDate.HasValue &&
                   hold.DueDate.Value.ToUniversalTime() < now;
        }
    }
}
