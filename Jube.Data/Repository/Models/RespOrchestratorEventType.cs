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
    public enum RespOrchestratorEventType
    {
        LeadershipAcquired = 1,
        LeadershipLost = 2,
        PrimaryAdopted = 3,
        TopologyFormed = 4,
        FailoverWithheld = 5,
        FailoverStarted = 6,
        FailoverCompleted = 7,
        FailoverTimedOut = 8,
        OwnershipRestored = 9,
        GenerationHardened = 10,
        NodeMet = 11,
        NodeForgotten = 12,
        ReplicaAttached = 13,
        ReplicaLagging = 14,
        StalePrimaryDemoted = 15,
        SplitOwnership = 16,
        StateForeign = 17,
        QuorumDegraded = 18,
        QuorumLost = 19,
        QuorumRestored = 20,
        RosterShrunk = 21,
        ExternalManagerDetected = 22,
        ActionNotConverging = 23,
        DisabledOnInstance = 24,
        PrimaryRoleLost = 25
    }
}
