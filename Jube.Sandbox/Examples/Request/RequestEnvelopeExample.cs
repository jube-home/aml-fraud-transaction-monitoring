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

using System.Text;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;
using Newtonsoft.Json.Linq;

namespace Jube.Sandbox.Examples.Request
{
    public class RequestEnvelopeExample : IInlineScript
    {
        [RequestEvent]
        public Task<bool> UnwrapAsync(Context context, InlineScriptEvent<byte[]> e)
        {
            var envelope = JObject.Parse(Encoding.UTF8.GetString(e.Value));

            if (envelope["envelope"]?["body"] is not JObject body)
            {
                return Task.FromResult(false);
            }

            e.Value = Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None));

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
