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
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;

namespace Jube.Data.Query.GetAskJoobyRunMonitorListQuery
{
    public static class AskJoobyRunMonitorStates
    {
        public const byte RunningStatus = 1;
        public const byte CompletedStatus = 2;
        public const byte FailedStatus = 3;
        public const byte CancelledStatus = 4;
        public const byte CompletedStop = 1;
        public const byte ErrorStop = 13;
        public const byte CancelledStop = 14;
        public const byte UserStoppedStop = 15;
        public const byte DriftStop = 16;
        public const byte AbandonedStop = 17;

        public static AskJoobyRunMonitorState Of(byte? statusId, byte? stopReasonId, DateTime? activityDate,
            DateTime liveSince)
        {
            if (stopReasonId == AbandonedStop)
            {
                return AskJoobyRunMonitorState.Abandoned;
            }

            if (statusId == CancelledStatus || stopReasonId is CancelledStop or UserStoppedStop)
            {
                return AskJoobyRunMonitorState.Stopped;
            }

            if (statusId == FailedStatus || stopReasonId == ErrorStop)
            {
                return AskJoobyRunMonitorState.Failed;
            }

            if (statusId == RunningStatus || statusId is null)
            {
                return activityDate >= liveSince
                    ? AskJoobyRunMonitorState.Live
                    : AskJoobyRunMonitorState.Abandoned;
            }

            return stopReasonId is null or CompletedStop
                ? AskJoobyRunMonitorState.Completed
                : AskJoobyRunMonitorState.WrappedUp;
        }
    }
}
