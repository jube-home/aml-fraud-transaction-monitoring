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

using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public readonly struct ReplayEffects(bool isReplay, ReplayOptIn optIns)
    {
        public static ReplayEffects Live => default;

        public static ReplayEffects Of(EntityAnalysisModelInstanceEntryPayload payload, ReplayOptIn optIns)
        {
            return new ReplayEffects(
                payload?.EntityAnalysisModelReprocessingRuleInstanceId.HasValue == true, optIns);
        }

        public bool IsReplay => isReplay;

        public bool Allows(ReplayEffect effect)
        {
            if (!isReplay)
            {
                return true;
            }

            var required = ReplayDeclarations.RequiredOptIn(effect);

            return required != ReplayOptIn.None && (optIns & required) == required;
        }
    }
}
