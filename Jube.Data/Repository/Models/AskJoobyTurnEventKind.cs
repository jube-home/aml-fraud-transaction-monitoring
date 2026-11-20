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

namespace Jube.Data.Repository.Models
{
    public enum AskJoobyTurnEventKind : short
    {
        PlanWritten = 1,
        PlanUpdated = 2,
        Anchored = 3,
        SoftSteer = 4,
        DriftDetected = 5,
        DriftSteer = 6,
        WrapUp = 7,
        UserStop = 8,
        UserSteer = 9,
        Replan = 10,
        Refusal = 11,
        Resume = 12,
        UserFlag = 13,
        CompactionFailed = 14,
        Compacted = 15,
        OnTaskVerdict = 16
    }
}
