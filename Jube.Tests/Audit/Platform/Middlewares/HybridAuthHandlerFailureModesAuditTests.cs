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
using System.Security.Claims;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HybridAuthHandlerFailureModesAuditTests(DatabaseFixture fixture)
    {
        private const string Probe = "/api/Me";

        private static string Forged(PenTestHost host, string name, string? key = null, string? issuer = null,
            string? audience = null, DateTime? expires = null, bool withName = true)
        {
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, name) };

            if (withName)
            {
                claims.Add(new Claim(ClaimTypes.Name, name));
            }

            return TokenForgery.Create(claims, key ?? host.JwtKey,
                issuer ?? host.Environment.AppSettings("JWTValidIssuer"),
                audience ?? host.Environment.AppSettings("JWTValidAudience"), DateTime.UtcNow.AddHours(-2),
                expires ?? DateTime.UtcNow.AddMinutes(15));
        }

        private async Task<List<(string Label, string Credential, Func<PenTestClient, Task<PenTestResponse>> Send)>>
            CasesAsync(PenTestHost host)
        {
            var suffix = Guid.NewGuid().ToString("N");
            var deleted = $"ZzTestFailDeleted{suffix}";
            var locked = $"ZzTestFailLocked{suffix}";
            var inactive = $"ZzTestFailInactive{suffix}";

            await AuditUsers.InsertAsync(fixture, deleted, deleted: 1);
            await AuditUsers.InsertAsync(fixture, locked, passwordLocked: 1);
            await AuditUsers.InsertAsync(fixture, inactive, 0);

            var seeded = fixture.Seed.UserWithPermission;

            var cases = new List<(string, string, Func<PenTestClient, Task<PenTestResponse>>)>
            {
                ("no credentials", "", c => Anonymous(c).GetAsync(Probe))
            };

            Cookie("garbage cookie", "garbage");
            Cookie("expired", Forged(host, seeded, expires: DateTime.UtcNow.AddMinutes(-10)));
            Cookie("other key", Forged(host, seeded, key: "another-signing-key-0123456789-0123456789"));
            Cookie("alg none", UnsignedJwt.Create(seeded, host.Environment.AppSettings("JWTValidIssuer"),
                host.Environment.AppSettings("JWTValidAudience"), DateTime.UtcNow.AddMinutes(15)));
            Cookie("wrong issuer", Forged(host, seeded, issuer: "other"));
            Cookie("wrong audience", Forged(host, seeded, audience: "other"));
            Cookie("no name claim", Forged(host, seeded, withName: false));
            Cookie("soft deleted user", Forged(host, deleted));
            Cookie("locked user", Forged(host, locked));
            Cookie("inactive user", Forged(host, inactive));
            Header("empty bearer", "Authorization", "Bearer ");
            Header("basic", "Authorization", "Basic abc");
            Header("empty api key", "X-API-KEY", "");
            Header("oversized api key", "X-API-KEY", new string('A', 10_000));

            return cases;

            PenTestClient Anonymous(PenTestClient client) => client;

            void Cookie(string label, string token)
            {
                cases.Add((label, token, c => c.WithCookie($"authentication-jwt={token}").GetAsync(Probe)));
            }

            void Header(string label, string name, string value)
            {
                cases.Add((label, value, c => c.WithHeader(name, value).GetAsync(Probe)));
            }
        }

        [Fact]
        public async Task EveryCredentialFailureModeIsRejectedWith401WithoutIssuingCookiesOrEchoingTheCredentialAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);
            var failures = new List<string>();

            foreach (var (label, credential, send) in await CasesAsync(host))
            {
                var response = await send(host.As(PenTestUser.Anonymous));

                if (response.Status != 401)
                {
                    failures.Add($"{label}: status {response.Status}");
                }

                if (response.HeaderValues("Set-Cookie").Any(c => c.StartsWith("authentication-jwt=")))
                {
                    failures.Add($"{label}: issued a session cookie");
                }

                if (response.Header("X-Session-Expiry") != null)
                {
                    failures.Add($"{label}: published a session expiry");
                }

                if (credential.Length > 8 && response.Body.Contains(credential, StringComparison.Ordinal))
                {
                    failures.Add($"{label}: echoed the credential");
                }
            }

            failures.Should().BeEmpty(string.Join("; ", failures));
        }
    }
}