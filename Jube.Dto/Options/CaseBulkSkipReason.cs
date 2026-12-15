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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum CaseBulkSkipReason
    {
        [Description("Done")] None = 0,

        [Description("The case was not found or is not visible")]
        NotFound = 1,

        [Description("The case is already closed")]
        AlreadyClosed = 2,

        [Description("The case is held by another user or changed meanwhile")]
        Conflict = 3,

        [Description("The request was not valid for this case")]
        Invalid = 4,

        [Description("The case still has open checklist items or open process steps")]
        ChecklistIncomplete = 5,

        [Description("Closing the case was sent to a process for review and is waiting for it")]
        DecisionPending = 6,

        [Description(
            "The process that decides closing the case, or the engine that lists its open steps, is not available")]
        DecisionUnavailable = 7,

        [Description("A process the case started is still running and holds the case")]
        ProcessRunning = 8
    }
}