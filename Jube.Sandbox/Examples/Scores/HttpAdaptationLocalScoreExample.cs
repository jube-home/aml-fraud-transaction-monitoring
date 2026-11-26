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

using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;
using Jube.HttpAdaptationProtocol;

namespace Jube.Sandbox.Examples.Scores
{
    public class HttpAdaptationLocalScoreExample : IInlineScript
    {
        [HttpAdaptationEvent(Name = "DeviceRisk", Phase = EventPhase.Before)]
        public Task<bool> ScoreLowValueLocallyAsync(Context context, InlineScriptEvent<Adaptation> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("CurrencyAmount", out var amount) || amount.AsDouble() >= 10)
            {
                return Task.FromResult(false);
            }

            e.Value = new Adaptation { Value = 0.01 };
            e.Cancel = true;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
