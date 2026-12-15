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
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Endpoints;
using Jube.App.Endpoints.Query;
using Jube.App.Endpoints.Repository;
using Jube.App.Middlewares;
using Jube.App.Middlewares.Models;
using Jube.BackgroundJobs.PlatformHold;
using Jube.App.Code.ServiceChange;
using Jube.App.Code.Watcher;
using Jube.App.Wire;
using Jube.Service.Query.FormModel;
using Jube.Service.Query.GridModel;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Middlewares
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldMiddlewareTests : IDisposable
    {
        private static readonly string[] openPrefixes =
        [
            "/api/Invoke", "/api/Ready", "/api/Authentication", "/api/Session", "/api/AntiforgeryToken", "/api/Me",
            "/api/WireSchema", "/api/FormModel", "/api/GridModel", "/api/PlatformHold", "/api/EnvironmentSetting"
        ];

        private static readonly Lazy<(List<RouteEndpoint> Open, List<RouteEndpoint> Closed)> mapped = new(Map);

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        public PlatformHoldMiddlewareTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        public static IEnumerable<object[]> OpenRoutes()
        {
            return mapped.Value.Open.Select(s => new object[] { Describe(s) });
        }

        private static string Describe(RouteEndpoint endpoint)
        {
            var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [];

            return $"{string.Join(",", methods)} {endpoint.RoutePattern.RawText}";
        }

        private static (List<RouteEndpoint> Open, List<RouteEndpoint> Closed) Map()
        {
            var builder = WebApplication.CreateBuilder();
            foreach (var service in new[]
                     {
                         typeof(ILog), typeof(Jube.DynamicEnvironment.DynamicEnvironment),
                         typeof(IStringLocalizerFactory), typeof(IServiceChangeBus),
                         typeof(ServiceChangeStreamRegistry), typeof(WatcherStreamRegistry),
                         typeof(FormModelRegistry), typeof(GridModelRegistry), typeof(WireTypeRegistry),
                         typeof(IAntiforgery)
                     })
            {
                builder.Services.AddSingleton(service, _ => null!);
            }

            var app = builder.Build();

            app.MapMeEndpoints();
            app.MapSessionEndpoints();
            app.MapAntiforgeryTokenEndpoints();
            app.MapAuthenticationEndpoints();
            app.MapInvokeEndpoints();
            app.MapWireSchemaEndpoints();
            app.MapFormModelEndpoints();
            app.MapGridModelEndpoints();
            app.MapReadyEndpoints();
            app.MapPlatformHoldEndpoints();
            app.MapEnvironmentSettingEndpoints();
            app.MapFirstResponderInstanceEndpoints();
            app.MapSanctionExemptionEndpoints();
            app.MapUserNotificationEndpoints();

            var all = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
                .Where(w => w.RoutePattern.RawText!.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var open = all.Where(w => openPrefixes.Any(a => IsUnder(w.RoutePattern.RawText!, a))).ToList();

            return (open, [.. all.Except(open)]);
        }

        private static bool IsUnder(string route, string prefix)
        {
            return route.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                   || route.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
        }

        private static DefaultHttpContext Context(string path, Endpoint? endpoint = null)
        {
            var context = new DefaultHttpContext
                { Request = { Path = path }, Response = { Body = new MemoryStream() } };
            context.SetEndpoint(endpoint);

            return context;
        }

        private static async Task<bool> InvokeAsync(HttpContext context)
        {
            var reached = false;

            var middleware = new PlatformHoldMiddleware(_ =>
            {
                reached = true;

                return Task.CompletedTask;
            });

            await middleware.InvokeAsync(context, localizers);

            return reached;
        }

        private static Task<JsonDocument> BodyAsync(HttpContext context)
        {
            context.Response.Body.Position = 0;

            return JsonDocument.ParseAsync(context.Response.Body);
        }

        [Fact]
        public void EveryRouteOfTheOpenSetCarriesTheMetadataAndNoOtherRouteDoes()
        {
            mapped.Value.Open.Should().NotBeEmpty();
            mapped.Value.Closed.Should().NotBeEmpty();

            mapped.Value.Open.Should().OnlyContain(o =>
                o.Metadata.GetMetadata<AllowDuringPlatformHoldMetadata>() != null);

            mapped.Value.Closed.Should().OnlyContain(o =>
                o.Metadata.GetMetadata<AllowDuringPlatformHoldMetadata>() == null);

            foreach (var prefix in openPrefixes)
            {
                mapped.Value.Open.Should().Contain(c => IsUnder(c.RoutePattern.RawText!, prefix), prefix);
            }
        }

        [Fact]
        public async Task WhenHeldAnOrdinaryApiCallGetsTheMaintenanceResponseAndNeverReachesTheEndpointAsync()
        {
            PlatformHoldGate.Set(true);

            var context = Context("/api/FirstResponderInstance", mapped.Value.Closed.First());

            (await InvokeAsync(context)).Should().BeFalse();

            context.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
            context.Response.Headers.RetryAfter.ToString().Should().NotBeEmpty();
            context.Response.Headers.CacheControl.ToString().Should().Be("no-store");
            context.Response.Headers["X-Platform-Hold"].ToString().Should().Be("true");
            context.Response.ContentType.Should().StartWith("application/json");

            using var body = await BodyAsync(context);

            body.RootElement.GetProperty("code").GetString().Should().Be("PlatformHold");
            body.RootElement.GetProperty("message").GetString().Should().NotBeNullOrWhiteSpace();
            body.RootElement.EnumerateObject().Select(s => s.Name).Should().BeEquivalentTo("code", "message");
        }

        [Fact]
        public async Task WhenHeldEveryClosedRouteAndAnUnmatchedApiPathIsTurnedAwayAsync()
        {
            PlatformHoldGate.Set(true);

            foreach (var endpoint in mapped.Value.Closed)
            {
                var context = Context(endpoint.RoutePattern.RawText!, endpoint);

                (await InvokeAsync(context)).Should().BeFalse(Describe(endpoint));
                context.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable, Describe(endpoint));
            }

            var unmatched = Context("/api/NoSuchThing");

            (await InvokeAsync(unmatched)).Should().BeFalse();
            unmatched.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);

            var shouting = Context("/API/Transactions", mapped.Value.Closed.First());

            (await InvokeAsync(shouting)).Should().BeFalse();
        }

        [Theory]
        [MemberData(nameof(OpenRoutes))]
        public async Task WhenHeldEachOpenEndpointStillPassesAsync(string route)
        {
            PlatformHoldGate.Set(true);

            var endpoint = mapped.Value.Open.Single(s => Describe(s) == route);
            var context = Context(endpoint.RoutePattern.RawText!, endpoint);

            (await InvokeAsync(context)).Should().BeTrue(route);
            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK, route);
            context.Response.Headers.ContainsKey("X-Platform-Hold").Should().BeFalse(route);
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/login")]
        [InlineData("/sw.js")]
        [InlineData("/assets/index-abc123.js")]
        [InlineData("/maintenance")]
        [InlineData("/swagger/v1/swagger.json")]
        public async Task WhenHeldNothingOutsideTheApiIsTurnedAwayAsync(string path)
        {
            PlatformHoldGate.Set(true);

            var context = Context(path);

            (await InvokeAsync(context)).Should().BeTrue();
            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        }

        [Fact]
        public async Task WhenNotHeldEverythingPassesAsync()
        {
            PlatformHoldGate.Set(false);

            foreach (var endpoint in mapped.Value.Closed.Concat(mapped.Value.Open))
            {
                var context = Context(endpoint.RoutePattern.RawText!, endpoint);

                (await InvokeAsync(context)).Should().BeTrue(Describe(endpoint));
                context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            }

            (await InvokeAsync(Context("/api/NoSuchThing"))).Should().BeTrue();
            (await InvokeAsync(Context("/"))).Should().BeTrue();
        }

        [Fact]
        public async Task TheResponseIsPlainJsonEvenWhenTheCallerAsksForMessagePackAsync()
        {
            PlatformHoldGate.Set(true);

            var context = Context("/api/FirstResponderInstance", mapped.Value.Closed.First());
            context.Request.Headers.Accept = "application/x-msgpack";

            await InvokeAsync(context);

            context.Response.ContentType.Should().StartWith("application/json");

            using var body = await BodyAsync(context);

            body.RootElement.GetProperty("code").GetString().Should().Be("PlatformHold");
        }

        [Fact]
        public async Task TheMessageFollowsTheCultureOfTheRequestAsync()
        {
            PlatformHoldGate.Set(true);

            var original = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("fr");

                var french = Context("/api/FirstResponderInstance", mapped.Value.Closed.First());
                await InvokeAsync(french);

                CultureInfo.CurrentUICulture = new CultureInfo("en");

                var english = Context("/api/FirstResponderInstance", mapped.Value.Closed.First());
                await InvokeAsync(english);

                using var frenchBody = await BodyAsync(french);
                using var englishBody = await BodyAsync(english);

                frenchBody.RootElement.GetProperty("message").GetString().Should()
                    .NotBe(englishBody.RootElement.GetProperty("message").GetString());
            }
            finally
            {
                CultureInfo.CurrentUICulture = original;
            }
        }
    }
}