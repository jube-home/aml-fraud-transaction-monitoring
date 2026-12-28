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

using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.Engine.Queues
{
    public sealed class SwitchableHttpHandler : HttpMessageHandler
    {
        private int attempts;
        private volatile bool up;

        public int Attempts => attempts;

        public int Delivered { get; private set; }

        public void Recover()
        {
            up = true;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref attempts);

            if (!up)
            {
                throw new HttpRequestException("the provider is down");
            }

            Delivered++;

            // codeql[cs/local-not-disposed]
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}