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

using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code.Waf;
using Jube.App.Middlewares;
using Jube.Data.Poco;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Waf
{
    [Trait("Category", "Unit")]
    public sealed class WafMiddlewareTests
    {
        private static Jube.DynamicEnvironment.DynamicEnvironment Environment(bool enabled)
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["WafEnabled"] = enabled ? "True" : "False",
                ["WafMaxInspectionMilliseconds"] = "10000"
            });
        }

        private static DefaultHttpContext Context(string method, string path, string? contentType, string? body,
            string? queryValue = null)
        {
            var context = new DefaultHttpContext
            {
                Request =
                {
                    Method = method,
                    Path = path
                }
            };

            if (queryValue != null)
            {
                context.Request.QueryString = new QueryString("?q=" + queryValue);
            }

            if (body != null)
            {
                var bytes = Encoding.UTF8.GetBytes(body);
                context.Request.Body = new MemoryStream(bytes);
                context.Request.ContentLength = bytes.Length;
                context.Request.ContentType = contentType;
            }

            context.Response.Body = new MemoryStream();

            return context;
        }

        private static WafMiddleware Middleware(RequestDelegate next, bool enabled)
        {
            var environment = Environment(enabled);

            return new WafMiddleware(next, new WafInspector(WafTestRuleSets.SeededRegistry(), environment),
                environment, TestLog.NoOp);
        }

        [Fact]
        public async Task AJsonBodyAttackIsBlockedWithForbiddenAndDoesNotReachTheEndpointAsync()
        {
            var reached = false;

            var middleware = Middleware(_ =>
            {
                reached = true;

                return Task.CompletedTask;
            }, true);

            var context = Context("POST", "/api/Test", "application/json", "{\"name\":\"<script>alert(1)</script>\"}");

            await middleware.InvokeAsync(context);

            reached.Should().BeFalse();
            context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
            context.Response.ContentType.Should().StartWith("text/plain");

            context.Response.Body.Position = 0;
            using var reader = new StreamReader(context.Response.Body);
            var refusal = await reader.ReadToEndAsync();

            refusal.Should().Be(WafMiddleware.RefusalMessage);
            refusal.Should().Contain("web application firewall signature")
                .And.NotContain("XSS").And.NotContain("OWASP").And.NotContain("script");
        }

        [Fact]
        public async Task ABenignJsonBodyReachesTheEndpointWithTheBodyStillReadableAsync()
        {
            const string body = "{\"narrative\":\"an ordinary payment to ACME\"}";
            string? downstreamBody = null;

            var middleware = Middleware(async ctx =>
            {
                using var reader = new StreamReader(ctx.Request.Body);
                downstreamBody = await reader.ReadToEndAsync();
            }, true);

            var context = Context("POST", "/api/Test", "application/json", body);

            await middleware.InvokeAsync(context);

            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            downstreamBody.Should().Be(body);
        }

        [Fact]
        public async Task WhenDisabledAnAttackPassesThroughAsync()
        {
            var reached = false;

            var middleware = Middleware(_ =>
            {
                reached = true;

                return Task.CompletedTask;
            }, false);

            var context = Context("POST", "/api/Test", "application/json", "{\"name\":\"<script>alert(1)</script>\"}");

            await middleware.InvokeAsync(context);

            reached.Should().BeTrue();
            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        }

        [Fact]
        public async Task AQueryStringAttackIsBlockedAsync()
        {
            var reached = false;

            var middleware = Middleware(_ =>
            {
                reached = true;

                return Task.CompletedTask;
            }, true);

            var context = Context("GET", "/api/Test", null, null, "1%20UNION%20SELECT%20x");

            await middleware.InvokeAsync(context);

            reached.Should().BeFalse();
            context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task APathTraversalAttackIsBlockedAsync()
        {
            var reached = false;

            var middleware = Middleware(_ =>
            {
                reached = true;

                return Task.CompletedTask;
            }, true);

            var context = Context("GET", "/api/Test/../../etc/passwd", null, null);

            await middleware.InvokeAsync(context);

            reached.Should().BeFalse();
            context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }

        private static WafMiddleware CaseJsonExemptMiddleware(RequestDelegate next)
        {
            var signatures = new List<WafSignature>();
            var id = 1;

            foreach (var (name, category, pattern) in WafTestRuleSets.seededSignatures)
            {
                signatures.Add(new WafSignature
                {
                    Id = id++,
                    Name = name,
                    Category = category,
                    Pattern = pattern,
                    TargetScope = 7,
                    MatchTimeoutMilliseconds = 5000,
                    Drop = 1,
                    Active = 1
                });
            }

            var braces = signatures.Find(f => f.Name == "OWASP-SSTI-BRACES")!;

            var registry = WafTestRuleSets.RegistryFor(signatures,
            [
                new WafException
                {
                    Id = 1, Name = "Case archive json", RouteRegex = @"^/api/Case$", FieldRegex = @"^\$\.json$",
                    WafSignatureId = braces.Id, Active = 1
                }
            ]);

            var environment = Environment(true);

            return new WafMiddleware(next, new WafInspector(registry, environment), environment, TestLog.NoOp);
        }

        [Fact]
        public async Task ACaseUpdateCarryingTemplateBracesInItsArchiveJsonPassesButNoOtherFieldOrRouteDoesAsync()
        {
            var reached = 0;

            var middleware = CaseJsonExemptMiddleware(_ =>
            {
                reached++;

                return Task.CompletedTask;
            });

            const string archive = "{\"id\":1,\"json\":\"{\\\"hold\\\":{\\\"legs\\\":[{}]}}\"}";

            await middleware.InvokeAsync(Context("PUT", "/api/Case", "application/json", archive));
            reached.Should().Be(1);

            var otherField = Context("PUT", "/api/Case", "application/json", "{\"id\":1,\"note\":\"{{7*7}}\"}");
            await middleware.InvokeAsync(otherField);
            reached.Should().Be(1);
            otherField.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);

            var otherRoute = Context("PUT", "/api/CaseNote", "application/json", archive);
            await middleware.InvokeAsync(otherRoute);
            reached.Should().Be(1);
            otherRoute.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);

            var otherSignature = Context("PUT", "/api/Case", "application/json",
                "{\"id\":1,\"json\":\"<script>alert(1)</script>\"}");
            await middleware.InvokeAsync(otherSignature);
            reached.Should().Be(1);
            otherSignature.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }
    }
}