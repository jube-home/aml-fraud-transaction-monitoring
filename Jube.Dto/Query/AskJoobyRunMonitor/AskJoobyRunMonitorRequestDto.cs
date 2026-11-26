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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorRequestDto
    {
        [Description("Start of the period (UTC), by when the run started.")]
        [Key(0)]
        public DateTime? From { get; set; }

        [Description("End of the period (UTC).")]
        [Key(1)]
        public DateTime? To { get; set; }

        [Description("Only runs in this state, by identifier: 1 Live, 2 Completed, 3 WrappedUp, 4 Stopped, 5 Failed, 6 Abandoned; every state when omitted.")]
        [Key(2)]
        public int? StateId { get; set; }

        [Description("Only runs that stopped for this reason, by identifier: 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped, 16 Drift, 17 Abandoned.")]
        [Key(3)]
        public int? StopReasonId { get; set; }

        [Description("Only runs in which this agent slug took part.")]
        [Key(4)]
        public string? Agent { get; set; }

        [Description("Only runs of this user name.")]
        [Key(5)]
        public string? User { get; set; }

        [Description("Numeric identifier of the tenant to list; honoured for a landlord only, the caller's own tenant otherwise.")]
        [Key(6)]
        public int? TenantRegistryId { get; set; }

        [Description("Only runs that raised this health badge, by identifier: 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback, 4096 OffAsk, 8192 NotWhatIAsked.")]
        [Key(7)]
        public int? HealthFlagId { get; set; }

        [Description("Only runs that took at least this many seconds.")]
        [Key(8)]
        public int? MinDurationSeconds { get; set; }

        [Description("Only runs that used at least this many tokens.")]
        [Key(9)]
        public long? MinTokens { get; set; }

        [Description("Cursor: the identifier of the last run of the previous page; the first page when omitted.")]
        [Key(10)]
        public int? AfterId { get; set; }

        [Description("Runs per page; clamped to the service maximum.")]
        [Key(11)]
        public int? PageSize { get; set; }
    }
}
