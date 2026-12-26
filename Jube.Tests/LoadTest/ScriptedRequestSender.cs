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

using System.Globalization;
using System.Threading.Tasks;
using Jube.LoadTest.Interfaces;
using Jube.LoadTest.Models;

namespace Jube.Test.LoadTest
{
    public sealed class ScriptedRequestSender(ManualLoadClock clock, long serviceTicks) : IRequestSender
    {
        private static readonly RequestOutcome[] script =
        [
            RequestOutcome.Ok, RequestOutcome.Ok, RequestOutcome.Ok, RequestOutcome.Ok, RequestOutcome.Ok,
            RequestOutcome.Ok, RequestOutcome.Duplicate, RequestOutcome.Timeout, RequestOutcome.Refused,
            RequestOutcome.Reset, RequestOutcome.Http(500), RequestOutcome.Other
        ];

        public Task<RequestResult> SendAsync(string payload)
        {
            clock.Ticks += serviceTicks;

            var index = int.Parse(payload, CultureInfo.InvariantCulture);

            return Task.FromResult(new RequestResult(script[index % script.Length], false));
        }
    }
}