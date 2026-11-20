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

namespace Jube.Service.AskJoobyConversation.Models
{
    [Flags]
    public enum AskJoobyRunHealthFlag
    {
        None = 0,
        RetryLoop = 1,
        FanOut = 2,
        Bounce = 4,
        OffPlan = 8,
        Drift = 16,
        WrapUp = 32,
        GuardBlock = 64,
        EffortNoOutput = 128,
        Steered = 256,
        UserStopped = 512,
        AnomalousFinish = 1024,
        RoutingFallback = 2048,
        OffAsk = 4096,
        NotWhatIAsked = 8192
    }
}
