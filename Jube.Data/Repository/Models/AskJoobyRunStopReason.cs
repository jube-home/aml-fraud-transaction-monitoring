/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

namespace Jube.Data.Repository.Models
{
    public enum AskJoobyRunStopReason : byte
    {
        Completed = 1,
        SoftSteer = 2,
        IterationCap = 3,
        WallClock = 4,
        Idle = 5,
        Budget = 6,
        SpawnCap = 7,
        ToolCap = 8,
        Depth = 9,
        LoopDetected = 10,
        HandBackCap = 11,
        GuardBlock = 12,
        Error = 13,
        Cancelled = 14,
        UserStopped = 15,
        Drift = 16,
        Abandoned = 17,
        EvidenceGathered = 18
    }
}