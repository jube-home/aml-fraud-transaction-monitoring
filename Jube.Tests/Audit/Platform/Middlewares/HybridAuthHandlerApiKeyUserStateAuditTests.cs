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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Jube.Service.Invoke;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HybridAuthHandlerApiKeyUserStateAuditTests(DatabaseFixture fixture)
    {
        private HybridAuthHandlerHost Host()
        {
            return new HybridAuthHandlerHost(PlatformEnvironment.Create(fixture.ConnectionString), new TestLog(),
                async user =>
                {
                    await using var db = fixture.GetDbContext();

                    return await InvokeUserStateLoader.LoadAsync(db, user, TestLog.NoOp);
                });
        }

        private static DefaultHttpContext WithApiKey(string key)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers["X-API-KEY"] = key;

            return context;
        }

        [Fact]
        public async Task AKeyWorksWhileTheUserIsInGoodStandingAndFailsOnceThePasswordIsLockedAsync()
        {
            var name = $"ZzTestApiState{System.Guid.NewGuid():N}";
            await AuditUsers.InsertAsync(fixture, name);
            var issued = ApiKeyHelper.Generate(name, PlatformEnvironment.ApiHmacKey);
            var host = Host();
            host.KnowApiKeyHash(issued.ApiKeyHash);

            var before = await host.AuthenticateAsync(WithApiKey(issued.ApiKey));

            await using (var db = fixture.GetDbContext())
            {
                await db.UserRegistry.Where(w => w.Name == name).Set(s => s.PasswordLocked, (byte?)1).UpdateAsync();
            }

            var after = await host.AuthenticateAsync(WithApiKey(issued.ApiKey));

            before.Succeeded.Should().BeTrue();
            before.Principal!.Identity!.Name.Should().Be(name);
            after.Succeeded.Should().BeFalse();
            after.Failure!.Message.Should().Be("API Key Not Found.");
        }

        [Fact]
        public async Task AFreshHandlerWithEmptyCachesStillRefusesALockedUsersKeyAsync()
        {
            var name = $"ZzTestApiRestart{System.Guid.NewGuid():N}";
            await AuditUsers.InsertAsync(fixture, name, passwordLocked: 1);
            var issued = ApiKeyHelper.Generate(name, PlatformEnvironment.ApiHmacKey);
            var restarted = Host();
            restarted.KnowApiKeyHash(issued.ApiKeyHash);

            var result = await restarted.AuthenticateAsync(WithApiKey(issued.ApiKey));

            result.Succeeded.Should().BeFalse();
        }
    }
}