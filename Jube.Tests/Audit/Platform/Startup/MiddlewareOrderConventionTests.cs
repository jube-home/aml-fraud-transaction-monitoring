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
using System.Linq;
using FluentAssertions;
using Jube.Test.Migrations;
using Xunit;

namespace Jube.Test.Audit.Platform.Startup
{
    [Trait("Category", "Unit")]
    public sealed class MiddlewareOrderConventionTests
    {
        private static readonly string[] masterOrder =
        [
            "UseMiddleware<RequestHardeningMiddleware>",
            "UseRouting()",
            "UseRequestLocalization(",
            "UseAuthentication()",
            "UseAuthorization()",
            "UseMiddleware<EmptyBodyGuardMiddleware>",
            "UseMiddleware<WafMiddleware>",
            "UseMiddleware<GlobalHttpRateLimitMiddleware>",
            "UseMiddleware<TokenRefreshMiddleware>",
            "UseConditionalConnectionCloseWhenStopping()",
            "UseStatusCodePages(",
            "UseResponseHttpHeadersMiddleware()",
            "RequestTrackingMiddleware()",
            "UseStaticFiles(",
            "UseSwagger()",
            "UseEndpoints("
        ];

        [Fact]
        public void TheRequestPipelineKeepsTheMiddlewareOrderMasterHad()
        {
            var source = File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.App", "Startup.cs"));
            var configure = source[source.IndexOf("public void Configure(", StringComparison.Ordinal)..];

            var positions = masterOrder.Select(name => (name, index: configure.IndexOf(name, StringComparison.Ordinal)))
                .ToList();

            positions.Where(p => p.index < 0).Select(p => p.name).Should().BeEmpty();

            for (var i = 1; i < positions.Count; i++)
            {
                positions[i].index.Should().BeGreaterThan(positions[i - 1].index,
                    $"{positions[i].name} must come after {positions[i - 1].name}");
            }
        }
    }
}
