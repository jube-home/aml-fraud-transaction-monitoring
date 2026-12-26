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
using Jube.BackgroundJobs.PlatformHold;
using Jube.Test.Audit.Platform.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Audit.Platform.Startup
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldMiddlewareBehaviourAuditTests
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static async Task<(MiddlewareProbe Probe, DefaultHttpContext Context)> RunAsync(string path,
            bool allowed = false)
        {
            var probe = new MiddlewareProbe();
            var context = MiddlewareProbe.Request("GET", path);
            context.Response.Body = new System.IO.MemoryStream();

            if (allowed)
            {
                context.SetEndpoint(new Endpoint(null,
                    new EndpointMetadataCollection(AllowDuringPlatformHoldMetadata.Instance),
                    "allowed"));
            }

            await new PlatformHoldMiddleware(probe.Next).InvokeAsync(context, localizers);

            return (probe, context);
        }

        [Fact]
        public async Task WhileHeldAnApiRequestIsAnsweredWith503AndTheHoldHeadersWithoutReachingAuthenticationAsync()
        {
            PlatformHoldGate.Set(true);

            try
            {
                var (probe, context) = await RunAsync("/api/Me");

                probe.NextCalled.Should().BeFalse();
                context.Response.StatusCode.Should().Be(503);
                context.Response.Headers["X-Platform-Hold"].ToString().Should().Be("true");
                context.Response.Headers.RetryAfter.ToString().Should().Be("5");
                context.Response.Headers.CacheControl.ToString().Should().Be("no-store");
                context.Response.Body.Position = 0;
                using var reader = new System.IO.StreamReader(context.Response.Body);
                (await reader.ReadToEndAsync()).Should().Contain("\"code\":\"PlatformHold\"");
            }
            finally
            {
                PlatformHoldGate.Set(false);
            }
        }

        [Fact]
        public async Task WhileHeldAnEndpointMarkedAllowedAndANonApiPathPassThroughAsync()
        {
            PlatformHoldGate.Set(true);

            try
            {
                (await RunAsync("/api/PlatformHold/Status", allowed: true)).Probe.NextCalled.Should().BeTrue();
                (await RunAsync("/login")).Probe.NextCalled.Should().BeTrue();
            }
            finally
            {
                PlatformHoldGate.Set(false);
            }
        }

        [Fact]
        public async Task WhenNotHeldEveryRequestPassesThroughAsync()
        {
            PlatformHoldGate.Set(false);

            var (probe, context) = await RunAsync("/api/Me");

            probe.NextCalled.Should().BeTrue();
            context.Response.StatusCode.Should().Be(200);
        }
    }
}