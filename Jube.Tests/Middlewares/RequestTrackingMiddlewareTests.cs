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
using FluentAssertions;
using Jube.App.Middlewares;
using Jube.App.Middlewares.Models;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Middlewares
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class RequestTrackingMiddlewareTests
    {
        private static DefaultHttpContext Context(string path, bool allowedDuringHold)
        {
            var context = new DefaultHttpContext { Request = { Path = path } };

            var metadata = allowedDuringHold
                ? new EndpointMetadataCollection(AllowDuringPlatformHoldMetadata.Instance)
                : EndpointMetadataCollection.Empty;

            context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, metadata, path));

            return context;
        }

        private static async Task<(int Active, int HoldRelevant)> DuringAsync(HttpContext context)
        {
            var seen = (0, 0);

            await new RequestTrackingMiddleware(_ =>
            {
                seen = (RequestTrackingMiddleware.ActiveRequests, RequestTrackingMiddleware.HoldRelevantRequests);

                return Task.CompletedTask;
            }).InvokeAsync(context);

            return seen;
        }

        [Fact]
        public async Task AnOrdinaryApiRequestCountsAsBothActiveAndHoldRelevantAsync()
        {
            var active = RequestTrackingMiddleware.ActiveRequests;
            var relevant = RequestTrackingMiddleware.HoldRelevantRequests;

            var during = await DuringAsync(Context("/api/Cases", false));

            during.Should().Be((active + 1, relevant + 1));
            RequestTrackingMiddleware.ActiveRequests.Should().Be(active);
            RequestTrackingMiddleware.HoldRelevantRequests.Should().Be(relevant);
        }

        [Fact]
        public async Task ARequestToAnEndpointOpenDuringTheHoldCountsAsActiveButNotHoldRelevantAsync()
        {
            var active = RequestTrackingMiddleware.ActiveRequests;
            var relevant = RequestTrackingMiddleware.HoldRelevantRequests;

            var during = await DuringAsync(Context("/api/Ready", true));

            during.Should().Be((active + 1, relevant));
            RequestTrackingMiddleware.ActiveRequests.Should().Be(active);
        }

        [Fact]
        public async Task ARequestOutsideTheApiCountsAsActiveButNotHoldRelevantAsync()
        {
            var active = RequestTrackingMiddleware.ActiveRequests;
            var relevant = RequestTrackingMiddleware.HoldRelevantRequests;

            var during = await DuringAsync(Context("/assets/index.js", false));

            during.Should().Be((active + 1, relevant));
        }

        [Fact]
        public async Task AFailedRequestIsStillTakenOffBothCountsAsync()
        {
            var active = RequestTrackingMiddleware.ActiveRequests;
            var relevant = RequestTrackingMiddleware.HoldRelevantRequests;

            var middleware = new RequestTrackingMiddleware(_ => throw new System.InvalidOperationException());

            await ((System.Func<Task>)(() => middleware.InvokeAsync(Context("/api/Cases", false)))).Should()
                .ThrowAsync<System.InvalidOperationException>();

            RequestTrackingMiddleware.ActiveRequests.Should().Be(active);
            RequestTrackingMiddleware.HoldRelevantRequests.Should().Be(relevant);
        }
    }
}
