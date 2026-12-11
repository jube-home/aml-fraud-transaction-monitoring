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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.ResilientNpgsqlConnection;
using Jube.Service.UserState;
using Npgsql;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Engine.Outage
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class DatabaseOutageAuthenticationTests(OutageAuthenticationScaffoldFixture fixture)
        : IClassFixture<OutageAuthenticationScaffoldFixture>
    {
        [Fact]
        public async Task ATokenIsRefusedOnInvokeWhileTheDatabaseIsUnreachableAsync()
        {
            var retries = PgRetryBudget.Shared;
            PgRetryBudget.ConfigureShared(0);

            try
            {
                var scaffold = await fixture.CreateIsolatedAsync();
                var apiKey = await OutageApiKeys.IssueAsync(scaffold);
                await using var host = await ApiKeyInvokeHost.StartAsync(fixture.Engine, apiKey);

                await Probe.EventuallyAsync(async () => (await host.TagAsync(Guid.Empty, "outage")).Status == 200,
                    "the API key has been loaded");

                var admitted = await host.InvokeWithBearerAsync(scaffold.ModelGuid, Payload(), scaffold.UserName);
                admitted.Status.Should().Be(200, admitted.Body);

                fixture.Proxy.Cut();

                try
                {
                    var refused = await host.InvokeWithBearerAsync(scaffold.ModelGuid, Payload(), scaffold.UserName);
                    refused.Status.Should().Be(401, refused.Body);
                }
                finally
                {
                    fixture.Proxy.Restore();
                }
            }
            finally
            {
                PgRetryBudget.ConfigureShared(retries);
            }
        }

        [Fact]
        public async Task AnApiKeyUserBlockedAndAnnouncedByAnotherNodeIsRefusedAndAdmittedAgainWhenUnblockedAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var apiKey = await OutageApiKeys.IssueAsync(scaffold);
            await using var host = await ApiKeyInvokeHost.StartAsync(fixture.Engine, apiKey);

            await Probe.EventuallyAsync(async () => (await host.TagAsync(Guid.Empty, "outage")).Status == 200,
                "the API key has been loaded");

            (await host.InvokeAsync(scaffold.ModelGuid, Payload())).Status.Should().Be(200);

            await SetActiveAsync(scaffold, 0);

            (await host.InvokeAsync(scaffold.ModelGuid, Payload())).Status.Should().Be(200,
                "the state of the user is held, so the database is not read on a request");

            await fixture.Engine.CacheService.CacheUserStateRepository.PublishChangedAsync(scaffold.UserName);

            await Probe.EventuallyAsync(
                async () => (await host.InvokeAsync(scaffold.ModelGuid, Payload())).Status == 401,
                "the block announced by another node reaches this one");

            await SetActiveAsync(scaffold, 1);
            await fixture.Engine.CacheService.CacheUserStateRepository.PublishChangedAsync(scaffold.UserName);

            await Probe.EventuallyAsync(
                async () => (await host.InvokeAsync(scaffold.ModelGuid, Payload())).Status == 200,
                "the unblock announced by another node reaches this one");
        }

        [Fact]
        public async Task AnApiKeyUserWhoseStateIsNotHeldIsRefusedWhileTheDatabaseIsUnreachableAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var apiKey = await OutageApiKeys.IssueAsync(scaffold);
            await using var host = await ApiKeyInvokeHost.StartAsync(fixture.Engine, apiKey);

            await Probe.EventuallyAsync(async () => (await host.TagAsync(Guid.Empty, "outage")).Status == 200,
                "the API key has been loaded");

            UserStateChangeSignalRegistry.Current.Changed(scaffold.UserName);

            fixture.Proxy.Cut();

            try
            {
                var refused = await host.InvokeAsync(scaffold.ModelGuid, Payload());
                refused.Status.Should().Be(401, refused.Body);
            }
            finally
            {
                fixture.Proxy.Restore();
            }

            await Probe.EventuallyAsync(
                async () => (await host.InvokeAsync(scaffold.ModelGuid, Payload())).Status == 200,
                "the user is admitted again once the database has returned");
        }

        private static async Task SetActiveAsync(ModelScaffold scaffold, int active)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                "UPDATE \"UserRegistry\" SET \"Active\" = @active WHERE \"Id\" = @id", connection);
            command.Parameters.AddWithValue("active", active);
            command.Parameters.AddWithValue("id", scaffold.UserRegistryId);
            (await command.ExecuteNonQueryAsync()).Should().Be(1);
        }

        private static PayloadBuilder Payload()
        {
            var token = Guid.NewGuid().ToString("N");

            return Payloads.Example().With("TxnId", token).With("AccountId", $"account-{token}")
                .With("ChannelId", "HoldMock").With("CurrencyAmount", "100.5");
        }
    }
}
