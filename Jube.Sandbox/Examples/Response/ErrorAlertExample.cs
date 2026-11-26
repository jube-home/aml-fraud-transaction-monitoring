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
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Response
{
    public class ErrorAlertExample : IInlineScript
    {
        [ErrorEvent]
        public Task<bool> RaiseTheAlarmAsync(Context context, InlineScriptEvent<Exception> e)
        {
            context.Bag["LastError"] = e.Value.Message;

            context.Log.Error(
                $"Invocation {context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} failed with {e.Name}: {e.Value.Message}");

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
