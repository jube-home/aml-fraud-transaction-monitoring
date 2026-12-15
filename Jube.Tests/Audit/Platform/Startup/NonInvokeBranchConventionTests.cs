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
using System.IO;
using FluentAssertions;
using Jube.Test.Migrations;
using Xunit;

namespace Jube.Test.Audit.Platform.Startup
{
    [Trait("Category", "Unit")]
    public sealed class NonInvokeBranchConventionTests
    {
        private static string Configure()
        {
            var source = File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.App", "Startup.cs"));

            return source[source.IndexOf("public void Configure(", StringComparison.Ordinal)..];
        }

        [Theory]
        [InlineData("UseMiddleware<PlatformHoldMiddleware>")]
        [InlineData("UseMiddleware<GlobalHttpRateLimitMiddleware>")]
        [InlineData("UseMiddleware<TokenRefreshMiddleware>")]
        [InlineData("UseExceptionHandler(")]
        [InlineData("UseStatusCodePages(")]
        public void TheseMiddlewaresRunOnlyOffTheInvokePath(string marker)
        {
            var configure = Configure();
            var at = configure.IndexOf(marker, StringComparison.Ordinal);

            at.Should().BeGreaterThan(0);
            configure[Math.Max(0, at - 330)..at].Should().Contain("UseWhen(").And
                .Contain("!httpContext.Request.Path.StartsWithSegments(\"/api/invoke\"");
        }

        [Theory]
        [InlineData("app.UseMiddleware<RequestHardeningMiddleware>")]
        [InlineData("app.UseAuthentication()")]
        [InlineData("app.UseAuthorization()")]
        [InlineData("app.UseMiddleware<EmptyBodyGuardMiddleware>")]
        [InlineData("app.UseMiddleware<WafMiddleware>")]
        public void TheseMiddlewaresApplyToTheInvokePathToo(string marker)
        {
            var configure = Configure();
            var at = configure.IndexOf(marker, StringComparison.Ordinal);

            at.Should().BeGreaterThan(0);
            configure[Math.Max(0, at - 60)..at].Should().NotContain("UseWhen(").And.NotContain("/api/invoke");
        }
    }
}