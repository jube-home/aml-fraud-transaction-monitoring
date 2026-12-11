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

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public enum ReplayEffect
    {
        HttpAdaptationCall = 1,
        AmqpPublish = 2,
        SvirfdRemoteLookup = 3,
        SanctionsCacheWrite = 4,
        ResponseElevationLimit = 5,
        BillingJournal = 6,
        ModelCounters = 7,
        GatewayCounters = 8,
        ActivationCounters = 9,
        PerformanceAccumulators = 10,
        PayloadCacheWrite = 11,
        RespMessageQueue = 12,
        CaseCreation = 13,
        ResponseElevationRangeActions = 14,
        ActivationWatcher = 15,
        ProcessQueue = 16,
        TtlCounterIncrement = 17
    }
}
