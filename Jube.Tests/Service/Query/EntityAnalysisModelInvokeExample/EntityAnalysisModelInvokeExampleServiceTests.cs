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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Dto.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Exceptions.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Query.EntityAnalysisModelInvokeExample.Support;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.EntityAnalysisModelInvokeExample
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelInvokeExampleServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Stub = "http://stub.invalid:5002";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> modelIds = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> userNames = [];

        // codeql[cs/local-not-disposed]
        private readonly StubHttpHandler handler = new((_, _) => Task.FromResult(new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK, Content = new StringContent("{}")
        }));

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var roles = roleIds.Select(id => (int?)id).ToList();
            var models = modelIds.Select(id => (int?)id).ToList();

            await dbContext.EntityAnalysisModelRequestXpath.Where(w => models.Contains(w.EntityAnalysisModelId))
                .DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
            await dbContext.RoleRegistryPermission.Where(w => roles.Contains(w.RoleRegistryId)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => userNames.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => userNames.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        private Task<EntityAnalysisModelInvokeExampleService> ServiceAsync(DbContext dbContext, string? userName,
            string? proxy = null, string? stub = null)
        {
            var settings = new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["EnableModelTestRequestProxy"] = proxy ?? "False"
            };

            if (stub != null)
            {
                settings["ModelTestRequestProxyStub"] = stub;
            }

            return EntityAnalysisModelInvokeExampleService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestDynamicEnvironment.Create(settings), TestLog.NoOp,
                new InvokeExampleRelay(handler, TimeSpan.FromSeconds(5)));
        }

        private async Task<(string UserName, int TenantId)> UserAsync(DbContext dbContext, params int[] permissions)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}IexTenant{suffix}",
                Active = 1, Locked = 0, Deleted = 0, Landlord = 0, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            tenantIds.Add(tenantId);

            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.RoleRegistry
            {
                Guid = roleGuid,
                Name = $"{DatabaseFixture.Prefix}IexRole{suffix}",
                Active = 1, Locked = 0, Deleted = 0, TenantRegistryId = tenantId, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            roleIds.Add(roleId);

            foreach (var permission in permissions)
            {
                await dbContext.InsertAsync(new Data.Poco.RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    PermissionSpecificationId = permission,
                    RoleRegistryId = roleId,
                    Active = 1, Locked = 0, Deleted = 0, Version = 1,
                    CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
                });
            }

            var userName = $"{DatabaseFixture.Prefix}IexUser{suffix}";

            await dbContext.InsertAsync(new Data.Poco.UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1, PasswordLocked = 0, Deleted = 0, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            userNames.Add(userName);

            await dbContext.InsertAsync(new Data.Poco.UserInTenant { User = userName, TenantRegistryId = tenantId });

            return (userName, tenantId);
        }

        private async Task<(int Id, Guid Guid)> ModelAsync(DbContext dbContext, int tenantId, bool xml = false,
            byte deleted = 0)
        {
            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}IexModel{Guid.NewGuid():N}"[..40],
                Guid = guid,
                TenantRegistryId = tenantId,
                EntryXPath = xml ? "/Transaction/TxnId" : "$.TxnId",
                ReferenceDateXPath = xml ? "/Transaction/TxnDateTime" : "$.TxnDateTime",
                ReferenceDatePayloadLocationTypeId = 1,
                EntryPayloadLocationTypeId = (byte)(xml ? 2 : 1),
                Active = 1, Locked = 0, Deleted = deleted, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            modelIds.Add(id);

            foreach (var (name, active) in new (string, byte)[] { ("Amount", 1), ("Dormant", 0) })
            {
                await dbContext.InsertAsync(new Data.Poco.EntityAnalysisModelRequestXpath
                {
                    EntityAnalysisModelId = id,
                    Name = name,
                    DataTypeId = 3,
                    XPath = xml ? $"/Transaction/{name}" : $"$.{name}",
                    DefaultValue = "12.5",
                    Active = active, Locked = 0, Deleted = 0, Version = 1,
                    Guid = Guid.NewGuid(),
                    CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
                });
            }

            return (id, guid);
        }

        private static EntityAnalysisModelInvokeExampleRelayRequestDto Send(bool async = false, string? key = null) =>
            new() { Body = "{\"TxnId\":\"1\"}", Async = async, IdempotencyKey = key };

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public async Task CreateWithNoUserThrowsNotAuthenticatedAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => ServiceAsync(dbContext, userName));
        }

        [Fact]
        public async Task EveryOperationIsForbiddenWithoutPermission97Async()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 40);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "True", Stub);
            var credential = new InvokeRelayCredential(false, "key");

            var get = await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAsync(model.Id));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.RelayAsync(model.Id, Send(), credential));
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.RelayCallbackAsync(model.Id, Guid.NewGuid(), credential));

            get.RequiredSpecifications.Should().Equal(97);
            handler.Sent.Should().BeEmpty();
        }

        [Fact]
        public async Task AnotherTenantsADeletedAndAnUnknownModelAreNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var (_, otherTenantId) = await UserAsync(dbContext, 97);
            var foreign = await ModelAsync(dbContext, otherTenantId);
            var deleted = await ModelAsync(dbContext, tenantId, deleted: 1);
            var service = await ServiceAsync(dbContext, userName, "True", Stub);

            foreach (var id in new[] { foreign.Id, deleted.Id, int.MaxValue })
            {
                await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(id));
                await Assert.ThrowsAsync<NotFoundException>(() =>
                    service.RelayAsync(id, Send(), new InvokeRelayCredential(false, "key")));
            }

            handler.Sent.Should().BeEmpty();
        }

        [Fact]
        public async Task TheJsonExampleHoldsTheActiveRequestXPathsAndDirectSettingsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "False", Stub);

            var example = await service.GetAsync(model.Id);

            example.ContentType.Should().Be("application/json");
            example.Path.Should().Be($"/api/Invoke/EntityAnalysisModel/{model.Guid}");
            example.Body.Should().Contain("\"Amount\": 12.5").And.Contain("TxnId").And.Contain("TxnDateTime")
                .And.NotContain("Dormant");
            example.CouldNotPlace.Should().BeEmpty();
            example.MaximumRequestBytes.Should().Be(4000);
            example.EnableProxy.Should().BeFalse();
            example.ProxyStub.Should().BeNull();
        }

        [Fact]
        public async Task TheXmlModelGivesAnXmlExampleAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId, true);
            var service = await ServiceAsync(dbContext, userName);

            var example = await service.GetAsync(model.Id);

            example.ContentType.Should().Be("application/xml");
            example.Body.Should().StartWith("<Transaction>").And.Contain("<Amount>12.5</Amount>");
        }

        [Fact]
        public async Task RelayingWhileTheProxyIsOffIsNotFoundAndSendsNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "False", Stub);

            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.RelayAsync(model.Id, Send(), new InvokeRelayCredential(false, "key")));

            handler.Sent.Should().BeEmpty();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not a url")]
        [InlineData("ftp://host")]
        [InlineData("http://user:password@host:5002")]
        [InlineData("http://host:5002?x=1")]
        public async Task TheProxyWithNoUsableStubSaysItIsNotConfiguredAsync(string? stub)
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "True", stub);

            var example = await service.GetAsync(model.Id);
            var refused = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.RelayAsync(model.Id, Send(), new InvokeRelayCredential(false, "key")));

            example.EnableProxy.Should().BeTrue();
            example.ProxyStub.Should().BeNull();
            refused.Result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("RelayNotConfigured");
            handler.Sent.Should().BeEmpty();
        }

        [Fact]
        public async Task TheRelayPostsTheBodyToTheStubWithOnlyTheAllowedHeadersAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "True", Stub + "/");

            var response = await service.RelayAsync(model.Id, Send(false, "abc"),
                new InvokeRelayCredential(false, "the-key"));

            var sent = handler.Sent.Should().ContainSingle().Subject;
            sent.Method.Should().Be("POST");
            sent.Url.Should().Be($"{Stub}/api/Invoke/EntityAnalysisModel/{model.Guid}");
            sent.Body.Should().Be("{\"TxnId\":\"1\"}");
            sent.Headers.Keys.Should().BeEquivalentTo("Content-Type", "X-API-KEY", "Idempotency-Key");
            sent.Headers["X-API-KEY"].Should().Be("the-key");
            sent.Headers["Content-Type"].Should().Be("application/json");
            response.StatusCode.Should().Be(200);
        }

        [Fact]
        public async Task TheAsyncRelayAddsAsyncAndSendsTheSessionTokenAsBearerAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId, true);
            var service = await ServiceAsync(dbContext, userName, "True", Stub);

            await service.RelayAsync(model.Id, Send(true), new InvokeRelayCredential(true, "token"));

            var sent = handler.Sent.Should().ContainSingle().Subject;
            sent.Url.Should().EndWith($"/{model.Guid}/Async");
            sent.Headers["Authorization"].Should().Be("Bearer token");
            sent.Headers["Content-Type"].Should().Be("application/xml");
            sent.Headers.Should().NotContainKey("X-API-KEY");
        }

        [Fact]
        public async Task TheCallbackRelayGetsTheEntryWithATenSecondTimeoutAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "True", Stub);
            var entry = Guid.NewGuid();

            await service.RelayCallbackAsync(model.Id, entry, new InvokeRelayCredential(false, "key"));

            var sent = handler.Sent.Should().ContainSingle().Subject;
            sent.Method.Should().Be("GET");
            sent.Url.Should().Be($"{Stub}/api/Invoke/EntityAnalysisModel/Callback/{entry}?timeout=10");
            sent.Body.Should().BeNull();
        }

        [Theory]
        [InlineData("", null, "key", "BodyRequired")]
        [InlineData("{}", "bad\r\nX-Injected: 1", "key", "IdempotencyKeyInvalid")]
        [InlineData("{}", null, "bad\r\nX-Injected: 1", "CredentialInvalid")]
        public async Task ARequestThatCannotBeSentAsAHeaderOrHasNoBodyIsRefusedAsync(string body,
            string? idempotencyKey, string apiKey, string code)
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "True", Stub);

            var refused = await Assert.ThrowsAsync<DtoValidationException>(() => service.RelayAsync(model.Id,
                new EntityAnalysisModelInvokeExampleRelayRequestDto { Body = body, IdempotencyKey = idempotencyKey },
                new InvokeRelayCredential(false, apiKey)));

            refused.Result.Errors.Should().Contain(e => e.ErrorCode == code);
            handler.Sent.Should().BeEmpty();
        }

        [Fact]
        public async Task PreCancelledTokenThrowsOperationCanceledAndSendsNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (userName, tenantId) = await UserAsync(dbContext, 97);
            var model = await ModelAsync(dbContext, tenantId);
            var service = await ServiceAsync(dbContext, userName, "True", Stub);
            var credential = new InvokeRelayCredential(false, "key");

            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetAsync(model.Id, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.RelayAsync(model.Id, Send(), credential, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.RelayCallbackAsync(model.Id, Guid.NewGuid(), credential, cancelled.Token));

            handler.Sent.Should().BeEmpty();
        }

        [Fact]
        public async Task Permission97ExistsAndEveryAdministratorRoleHoldsItAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var name = await dbContext.PermissionSpecification.Where(w => w.Id == 97).Select(s => s.Name)
                .SingleAsync();
            var roles = await dbContext.RoleRegistry
                .Where(w => w.Name == "Administrator" && (w.Deleted == null || w.Deleted == 0))
                .Select(s => s.Id).ToListAsync();

            name.Should().Be("Send Model Test Request");
            roles.Should().NotBeEmpty();

            foreach (var roleId in roles)
            {
                (await dbContext.RoleRegistryPermission.CountAsync(w => w.RoleRegistryId == roleId
                                                                        && w.PermissionSpecificationId == 97
                                                                        && (w.Deleted == null || w.Deleted == 0)))
                    .Should().Be(1);
            }
        }
    }
}