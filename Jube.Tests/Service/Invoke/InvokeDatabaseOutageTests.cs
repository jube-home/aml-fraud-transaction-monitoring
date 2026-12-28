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
using System.Threading.Tasks;
using Jube.Cache.Resp.Callback;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;
using Jube.Dto.Invoke;
using Jube.Dto.Repository.Archive;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using ExhaustiveModel = Jube.Engine.Exhaustive.Models.ExhaustiveSearchInstance;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Jube.App.Middlewares;
using Jube.ResilientNpgsqlConnection;
using Jube.ResilientRespConnection;
using Jube.Resources;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Service.Invoke;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Security.Identity;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeDatabaseOutageTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        private const string Unseen = "outage-nobody";
        private bool reachable;
        private ApiKeyUserStateCache? userStates;

        private global::Jube.Engine.Engine Engine => fixture.Engine.Engine;
        private ModelScaffold Model => fixture.Shared;
        private int OtherTenant => Model.TenantRegistryId + 1_000_000;

        private static DbContext Open(string connectionString)
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(
                ShortTimeoutConnectionString.From(connectionString), TestLog.NoOp, 0);
        }

        private ApiKeyUserStateCache UserStates()
        {
            return userStates ??= new ApiKeyUserStateCache(fixture.Engine.Environment, TestLog.NoOp, null, null,
                async name =>
                {
                    await using var dbContext = Open(reachable
                        ? ModelScaffold.ConnectionString
                        : DatabaseOutageHost.UnreachableConnectionString);

                    return await InvokeUserStateLoader.LoadAsync(dbContext, name, TestLog.NoOp);
                });
        }

        private InvokeService Service(string userName, bool databaseReachable = false, bool apiKey = true)
        {
            reachable = databaseReachable;

            var localiser = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(InvokeResources));

            return new InvokeService(Engine, fixture.Engine.Environment, TestLog.NoOp, userName, localiser,
                () => Open(databaseReachable
                    ? ModelScaffold.ConnectionString
                    : DatabaseOutageHost.UnreachableConnectionString),
                apiKey ? UserStates() : null);
        }

        private async Task<(int Status, int Own, int Other)> TagAsync(string userName,
            Func<Task>? whileReachable = null, bool apiKey = true)
        {
            var options = ConfigurationOptions.Parse(ModelEngineHost.RespConnectionString);
            options.DefaultDatabase = 7;
            await using var multiplexer = await ConnectionMultiplexer.ConnectAsync(options);

            var own = new RespMessageQueueOwner(Model.TenantRegistryId, null);
            var other = new RespMessageQueueOwner(OtherTenant, null);

            var queue = new RespMessageQueue<TagMessage>(RespMessageQueueName.Tag,
                new RespMessageQueueConnection(new RespConnectionHolder(multiplexer),
                    new RespMessageQueueOptions
                    {
                        SerializerOptions = RespMessageQueueResolver.Options(true),
                        MaximumLength = 1000
                    }, TestLog.NoOp), () => [own, other]);

            await TestRespMessageQueues.TakeAllAsync(queue, own);
            await TestRespMessageQueues.TakeAllAsync(queue, other);

            var original = Engine.Context.ConcurrentQueues.PendingTagging;
            Engine.Context.ConcurrentQueues.PendingTagging = queue;

            try
            {
                if (whileReachable != null)
                {
                    await whileReachable();
                    await TestRespMessageQueues.TakeAllAsync(queue, own);
                    await TestRespMessageQueues.TakeAllAsync(queue, other);
                }

                var result = await Service(userName, apiKey: apiKey).TagAsync(new ArchiveTagDto
                {
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(), Tag = ["outage"]
                });

                return (result.IsForbid ? 403 : result.StatusCode,
                    (await TestRespMessageQueues.TakeAllAsync(queue, own)).Count,
                    (await TestRespMessageQueues.TakeAllAsync(queue, other)).Count);
            }
            finally
            {
                Engine.Context.ConcurrentQueues.PendingTagging = original;
            }
        }

        [Fact]
        public async Task ATagFromACallerSeenBeforeTheOutageIsEnqueuedUnderTheirTenantAsync()
        {
            var outcome = await TagAsync(Model.UserName, () => Service(Model.UserName, true).TagAsync(
                new ArchiveTagDto { EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(), Tag = ["seen"] }));

            Assert.Equal((200, 1, 0), outcome);
        }

        [Fact]
        public async Task ATagFromACallerNotYetSeenIsRefusedAndNotEnqueuedAsync()
        {
            Assert.Equal((403, 0, 0), await TagAsync(Model.UserName));
        }

        [Fact]
        public async Task ATagFromACallerByTokenReadsTheDatabaseAndFailsWhenItIsUnreachableAsync()
        {
            Assert.Equal((500, 0, 0), await TagAsync(Model.UserName, apiKey: false));
        }

        [Fact]
        public async Task ATagFromACallerWithNoTenantByAnyMeansIsRefusedAndNotEnqueuedAsync()
        {
            Assert.Equal((403, 0, 0), await TagAsync(Unseen));
        }

        private async Task<int> CallbackAsync(string userName, int tenantRegistryId)
        {
            var guid = Guid.NewGuid();

            Engine.Context.Services.CacheService.CacheCallbackPublishSubscribe.Callbacks
                .GetOrAdd(guid, _ => new TaskCompletionSource<Callback>())
                .SetResult(new Callback
                {
                    CreatedDate = DateTime.UtcNow, Payload = [.. "{}"u8], TenantRegistryId = tenantRegistryId
                });

            return (await Service(userName).CallbackAsync(guid, 1)).StatusCode;
        }

        [Fact]
        public async Task ACallbackIsRefusedWhenNothingIsKnownAsync()
        {
            Assert.Equal(408, await CallbackAsync(Model.UserName, OtherTenant));
            Assert.Equal(408, await CallbackAsync(Unseen, Model.TenantRegistryId));
            Assert.Equal(408, await CallbackAsync(Model.UserName, Model.TenantRegistryId));
        }

        [Fact]
        public async Task ACallbackOfTheTenantOfACallerSeenBeforeTheOutageIsAnsweredAsync()
        {
            await Service(Model.UserName, true).TagAsync(new ArchiveTagDto
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(), Tag = ["seen"]
            });

            Assert.Equal(200, await CallbackAsync(Model.UserName, Model.TenantRegistryId));
        }

        private static async Task<int> SanctionAsync(InvokeService service)
        {
            var result = await service.SanctionAsync(new SanctionSearchRequestDto { MultiPartString = "John Smith" });

            return result.IsForbid ? 403 : result.StatusCode;
        }

        [Fact]
        public async Task ASanctionRefusalKnownBeforeTheOutageStaysRefusedAsync()
        {
            Assert.Equal(403, await SanctionAsync(Service(Model.OtherUserName, true)));
            Assert.Equal(403, await SanctionAsync(Service(Model.OtherUserName)));
        }

        [Fact]
        public async Task ASanctionSearchByACallerNotYetSeenIsRefusedAsync()
        {
            Assert.Equal(403, await SanctionAsync(Service(Unseen)));
        }

        [Fact]
        public async Task ASanctionSearchAllowedBeforeTheOutageStaysAllowedAsync()
        {
            await using (var dbContext = Open(ModelScaffold.ConnectionString))
            {
                if (!await dbContext.RoleRegistryPermission.AnyAsync(w =>
                        w.RoleRegistryId == Model.RoleRegistryId && w.PermissionSpecificationId == 29))
                {
                    await dbContext.InsertWithInt32IdentityAsync(new RoleRegistryPermission
                    {
                        Guid = Guid.NewGuid(),
                        RoleRegistryId = Model.RoleRegistryId,
                        PermissionSpecificationId = 29,
                        Active = 1,
                        Locked = 0,
                        Deleted = 0,
                        Version = 1,
                        CreatedDate = DateTime.UtcNow,
                        CreatedUser = "OutageTests"
                    });
                }
            }

            Assert.Equal(200, await SanctionAsync(Service(Model.UserName, true)));
            Assert.Equal(200, await SanctionAsync(Service(Model.UserName)));
        }

        private async Task<int> RecallAsync(string userName)
        {
            for (var attempt = 1;; attempt++)
            {
                var snapshot = fixture.Engine.FindActiveModel(Model.ModelGuid).Required().Snapshot;
                var instance = new ExhaustiveModel { Guid = Guid.NewGuid() };
                snapshot.ExhaustiveModels.Add(instance);

                try
                {
                    var result = await Service(userName).ExhaustiveSearchInstanceAsync(instance.Guid.ToString(),
                        // codeql[cs/local-not-disposed]
                        _ => Task.FromResult(new MemoryStream([.. "not json"u8])));

                    var replaced = !ReferenceEquals(snapshot,
                        fixture.Engine.FindActiveModel(Model.ModelGuid).Required().Snapshot);

                    if (!replaced || attempt == TransientStep.Attempts)
                    {
                        return result.IsForbid ? 403 : result.StatusCode;
                    }
                }
                finally
                {
                    snapshot.ExhaustiveModels.Remove(instance);
                }
            }
        }

        [Fact]
        public async Task ARecallByACallerNotOnTheModelIsRefusedWhenNothingIsKnownAsync()
        {
            Assert.Equal(403, await RecallAsync(Model.OtherUserName));
            Assert.Equal(403, await RecallAsync(Unseen));
            Assert.Equal(400, await RecallAsync(Model.UserName));
        }
    }
}