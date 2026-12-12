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
using Jube.App.Code;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class AuthenticationSchemeHandlerAuditTests
    {
        private static async Task<(AuthenticationSchemeHandler Handler, DefaultHttpContext Context)> CreateAsync()
        {
            var handler = new AuthenticationSchemeHandler();
            var context = new DefaultHttpContext();
            await handler.InitializeAsync(new AuthenticationScheme("ZzTest", null, typeof(AuthenticationSchemeHandler)),
                context);

            return (handler, context);
        }

        [Fact]
        public async Task AuthenticateYieldsNoResultAndWritesNothingAsync()
        {
            var (handler, context) = await CreateAsync();

            var result = await handler.AuthenticateAsync();

            result.None.Should().BeTrue();
            context.Response.Headers.Should().BeEmpty();
            context.Response.StatusCode.Should().Be(200);
        }

        [Fact]
        public async Task ChallengeSetsUnauthorisedAndForbidSetsForbiddenWithNoHeaderOrBodyAsync()
        {
            var (handler, context) = await CreateAsync();

            await handler.ChallengeAsync(null);
            context.Response.StatusCode.Should().Be(401);

            await handler.ForbidAsync(null);
            context.Response.StatusCode.Should().Be(403);
            context.Response.Headers.Should().BeEmpty();
            context.Response.ContentLength.Should().BeNull();
        }
    }
}