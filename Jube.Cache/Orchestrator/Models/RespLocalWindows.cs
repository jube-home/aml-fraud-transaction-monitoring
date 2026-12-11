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

using Jube.Data.Repository.Models;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Cache.Orchestrator.Models
{
    public sealed record RespLocalWindows
    {
        public TimeSpan? PrimaryUnreachableFor { get; init; }

        public TimeSpan? FailoverConditionsMetFor { get; init; }

        public TimeSpan? FormationConditionsMetFor { get; init; }

        public TimeSpan? SplitOwnershipFor { get; init; }

        public long? LastPrimaryOffset { get; init; }

        public TimeSpan? NoOwnerFor { get; init; }

        public TimeSpan? IntentSeenFor { get; init; }

        public TimeSpan? FollowedUnreachableFor { get; init; }

        public string AbandonedSeenEntry { get; init; }

        public TimeSpan? AbandonedSeenFor { get; init; }

        public string LastFailoverSeenEntry { get; init; }

        public TimeSpan? LastFailoverSeenFor { get; init; }

        public TimeSpan? SinceLastMaintenanceAction { get; init; }

        public IReadOnlyList<RespActionAttempt> MaintenanceAttempts { get; init; } = [];

        public IReadOnlyDictionary<RespOrchestratorWithheldReason, TimeSpan> SinceWithheldReported { get; init; } =
            new Dictionary<RespOrchestratorWithheldReason, TimeSpan>();

        public IReadOnlyDictionary<RespOrchestratorEventType, TimeSpan> SinceEventReported { get; init; } =
            new Dictionary<RespOrchestratorEventType, TimeSpan>();
    }
}
