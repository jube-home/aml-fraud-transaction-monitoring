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
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.App.Code.Authorization.Interfaces;
using Jube.Data.Security.Models;
using Jube.Dto.Query.WireSchema;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Middlewares.Models;
using log4net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jube.Test.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class PermissionEndpointExtensionsTests : IAsyncLifetime
    {
        private const string Clerk = "clerk";
        private const string Analyst = "analyst";
        private const string Landlord = "landlord";
        private const string Homeless = "homeless";
        private const string ValidBody = "{\"method\":\"GET\",\"template\":\"t\",\"shape\":\"s\"}";

        private readonly GrantedPermissionValidationReader reader = new(
            new Dictionary<string, PermissionValidationDto>
            {
                [Clerk] = new() { Permissions = [5], ActiveUser = true, TenantRegistryId = 2 },
                [Analyst] = new() { Permissions = [14, 61], ActiveUser = true, TenantRegistryId = 2 },
                [Landlord] = new()
                    { Permissions = [5, 13, 14, 61], ActiveUser = true, Landlord = true, TenantRegistryId = 1 },
                [Homeless] = new() { Permissions = [5, 13, 14, 61], ActiveUser = true, Landlord = true }
            });

        private WebApplication app = null!;
        private HttpClient client = null!;
        private int reached;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            builder.Services.AddSingleton<ILog>(TestLog.NoOp);
            builder.Services.AddSingleton<IPermissionValidationReader>(reader);
            builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
            builder.Services.AddAuthentication(InvokeTestUserHandler.TestScheme)
                .AddScheme<AuthenticationSchemeOptions, InvokeTestUserHandler>(InvokeTestUserHandler.TestScheme, null);
            builder.Services.AddAuthorization();

            app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            var group = app.MapGroup("/api/Gate").RequireAuthorization().RefuseNullBody();

            group.MapPost("Permission", (WireSchemaRouteDto? body) =>
                {
                    Interlocked.Increment(ref reached);

                    return TypedResults.Ok(body?.Template ?? "reached-with-null");
                })
                .RequirePermission([13, 14]);

            group.MapGet("Landlord", () =>
                {
                    Interlocked.Increment(ref reached);

                    return TypedResults.Ok("landlord");
                })
                .RequireLandlord();

            group.MapGet("Both", () => TypedResults.Ok("both"))
                .RequirePermission([61])
                .RequireLandlord();

            await app.StartAsync();
            client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        }

        public async Task DisposeAsync()
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }

        private async Task<HttpResponseMessage> PostAsync(string? user, string body)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/Gate/Permission");
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");

            if (user != null)
            {
                request.Headers.Add(InvokeTestUserHandler.Header, user);
            }

            return await client.SendAsync(request);
        }

        private async Task<HttpResponseMessage> GetAsync(string user, string path)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add(InvokeTestUserHandler.Header, user);

            return await client.SendAsync(request);
        }

        [Fact]
        public async Task AUserHoldingNoListedPermissionIsRefusedBeforeAnInvalidBodyIsBoundAsync()
        {
            var malformed = await PostAsync(Clerk, "{\"method\":");
            var nullBody = await PostAsync(Clerk, "null");
            var valid = await PostAsync(Clerk, ValidBody);

            malformed.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            nullBody.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            valid.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            reached.Should().Be(0);
        }

        [Fact]
        public async Task AUserHoldingAnyListedPermissionPassesAndOnlyThenIsTheBodyCheckedAsync()
        {
            var valid = await PostAsync(Analyst, ValidBody);
            var malformed = await PostAsync(Analyst, "{\"method\":");
            var nullBody = await PostAsync(Analyst, "null");

            valid.StatusCode.Should().Be(HttpStatusCode.OK);
            (await valid.Content.ReadAsStringAsync()).Should().Contain("t");
            malformed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            nullBody.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            reached.Should().Be(1);
        }

        [Fact]
        public async Task AnAnonymousRequestStaysUnauthorisedAndReadsNoPermissionsAsync()
        {
            var anonymous = await PostAsync(null, "{\"method\":");

            anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            reader.Reads.Should().Be(0);
        }

        [Fact]
        public async Task TheLandlordGateAdmitsALandlordAndRefusesEveryoneElseAsync()
        {
            (await GetAsync(Landlord, "/api/Gate/Landlord")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await GetAsync(Analyst, "/api/Gate/Landlord")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await GetAsync(Clerk, "/api/Gate/Landlord")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            reached.Should().Be(1);
        }

        [Fact]
        public async Task CombinedGatesNeedEveryRequirementAndReadThePermissionsOnceAsync()
        {
            (await GetAsync(Landlord, "/api/Gate/Both")).StatusCode.Should().Be(HttpStatusCode.OK);
            reader.Reads.Should().Be(1);

            (await GetAsync(Analyst, "/api/Gate/Both")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            reader.Reads.Should().Be(2);
        }

        [Fact]
        public async Task AUserInNoTenantIsRefusedWhateverItsRoleHoldsAsync()
        {
            var malformed = await PostAsync(Homeless, "{\"method\":");
            var valid = await PostAsync(Homeless, ValidBody);

            malformed.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            valid.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await GetAsync(Homeless, "/api/Gate/Landlord")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            reached.Should().Be(0);
        }

        [Fact]
        public async Task AnUnreadablePermissionStoreNeverOpensTheGateAsync()
        {
            var response = await PostAsync(GrantedPermissionValidationReader.Unreadable, ValidBody);

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            reached.Should().Be(0);
        }

        [Fact]
        public void AnEmptyPermissionListIsRefusedWhenTheEndpointIsDeclared()
        {
            var declare = () => app.MapGroup("/api/Gate/Empty").RequirePermission([]);

            declare.Should().Throw<ArgumentOutOfRangeException>();
        }
    }
}