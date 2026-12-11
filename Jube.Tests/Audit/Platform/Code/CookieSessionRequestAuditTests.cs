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

using FluentAssertions;
using Jube.App.Code;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class CookieSessionRequestAuditTests
    {
        [Theory]
        [InlineData(true, false, false, true)]
        [InlineData(true, true, false, false)]
        [InlineData(true, false, true, false)]
        [InlineData(false, false, false, false)]
        [InlineData(false, true, false, false)]
        public void OnlyACookieWithNoAuthorisationOrApiKeyHeaderIsACookieSession(bool cookie, bool authorisation,
            bool apiKey, bool expected)
        {
            var context = new DefaultHttpContext();

            if (cookie)
            {
                context.Request.Headers.Cookie = "authentication-jwt=x";
            }

            if (authorisation)
            {
                context.Request.Headers.Authorization = "Bearer x";
            }

            if (apiKey)
            {
                context.Request.Headers["X-API-KEY"] = "x";
            }

            CookieSessionRequest.IsCookieSessionOnly(context.Request).Should().Be(expected);
        }
    }
}
