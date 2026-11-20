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

using Jube.AskJooby.Delegation.Models;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;

namespace Jube.AskJooby.Governance.Interfaces
{
    public interface ITurnGovernor
    {
        TurnGovernorOptions Options { get; }
        int ModelCalls { get; }
        TurnStopReason? HardReason { get; }
        TimeSpan? WallClockRemaining { get; }
        CancellationToken UserStopToken { get; }
        TurnAssessment Assess();
        void RecordModelCall();
        void RecordToolSignature(string toolName, string argumentsSignature);
        bool TryClaimSoftSteer(out string message);
        bool TryClaimRetrievalSteer(bool retrievedAnything, int agentsSpawned);
        void ForceStop(TurnStopReason reason);
        TurnStopReason? LastSoftReason { get; }
        void AttachSink(TurnEventSink sink);
        void ExemptFromDrift();
        void RecordSpawn(string agentType, SpawnAlignment alignment, bool admitted);
        void RecordToolOutcome(string toolName, bool spawn, string? resultText, bool failed);
        Task<DriftVerdict> EvaluateDriftAsync();
        Task EmitAsync(DriftEventKind kind, string detailJson);
        TurnHealthReport Health();
        bool TryTakeHealthChange(out TurnHealthReport report);
        TurnHealthLevel PeakHealthLevel { get; }
        TurnEffortGrade PeakHealthEffort { get; }
        bool HealthEnabled { get; }
        void NoteDepth(int depth);
    }
}
