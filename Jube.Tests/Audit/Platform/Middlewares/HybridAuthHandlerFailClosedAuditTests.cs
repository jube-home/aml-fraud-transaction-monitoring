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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class HybridAuthHandlerFailClosedAuditTests
    {
        [Fact]
        public async Task AFailingUserStateLookupFailsTheApiKeyClosedLogsOneErrorAndLeaksNothingToTheClientAsync()
        {
            var log = new TestLog();
            var host = new HybridAuthHandlerHost(PlatformEnvironment.Create(), log,
                _ => throw new InvalidOperationException("db down"));
            var issued = ApiKeyHelper.Generate("ZzTestApiUser", PlatformEnvironment.ApiHmacKey);
            host.KnowApiKeyHash(issued.ApiKeyHash);
            var context = new DefaultHttpContext();
            context.Request.Headers["X-API-KEY"] = issued.ApiKey;

            var result = await host.AuthenticateAsync(context);

            result.Succeeded.Should().BeFalse();
            result.Failure!.Message.Should().NotContain("db down");
            log.Entries.Count(e => e.Level == "ERROR").Should().Be(1);
        }
    }
}