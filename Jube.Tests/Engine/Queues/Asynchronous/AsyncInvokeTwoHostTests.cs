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
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Engine.Queues.Asynchronous
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class AsyncInvokeTwoHostTests(AsyncConsumerlessModelScaffoldFixture fixture)
        : IClassFixture<AsyncConsumerlessModelScaffoldFixture>
    {
        private static readonly HashSet<string> volatileMembers = new(StringComparer.OrdinalIgnoreCase)
        {
            "entityAnalysisModelGuid", "entityAnalysisModelName", "entityAnalysisModelInstanceGuid",
            "entityAnalysisModelInstanceName", "entityAnalysisModelInstanceEntryGuid", "createdDate",
            "invokeTaskPerformance", "responseTimePipeline", "logs", "otp", "content", "caseWorkflowGuid",
            "caseWorkflowStatusGuid", "entityAnalysisModelActivationRuleGuid", "suspendBypassDate",
            "prevailingEntityAnalysisModelActivationRuleId", "prevailingEntityAnalysisModelActivationRuleName"
        };

        [Fact]
        public async Task AnInvocationQueuedByOneHostIsProcessedByAnotherAndAnswersAsTheSynchronousOneDoesAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();

            var synchronous = await fixture.Api.InvokeAsync(scaffold, Payload("same-1", "account-1"));
            synchronous.Status.Should().Be(200, synchronous.Body);
            var accepted = await fixture.Api.InvokeAsync(scaffold, Payload("same-2", "account-2"), true);
            accepted.Status.Should().Be(200, accepted.Body);
            var entry = Guid.Parse(accepted.String("entityAnalysisModelInstanceEntryGuid")!);

            var queue = fixture.Engine.Engine.Context.ConcurrentQueues.PendingEntityInvoke;
            var owner = new RespMessageQueueOwner(scaffold.TenantRegistryId, scaffold.ModelGuid);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);

            await using var second = await ModelEngineHost.StartAsync();
            await ModelSync.SyncAsync(second, scaffold);

            var callback = await fixture.Api.SendAsync("GET",
                $"/api/Invoke/EntityAnalysisModel/Callback/{entry}?timeout=30000", scaffold.UserName);

            callback.Status.Should().Be(200, callback.Body);
            callback.String("EntityAnalysisModelInstanceEntryGuid").Should().Be(entry.ToString());
            Normalise(callback.Body, "2").Should().Be(Normalise(synchronous.Body, "1"));

            var synchronousEntry = Guid.Parse(synchronous.String("EntityAnalysisModelInstanceEntryGuid")!);
            await Probe.EventuallyAsync(
                async () => await Probe.ArchivedAsync([entry, synchronousEntry]) == 2, "both are archived");
            Normalise(await ArchivedJsonAsync(entry), "2").Should()
                .Be(Normalise(await ArchivedJsonAsync(synchronousEntry), "1"));
            await Probe.EventuallyAsync(
                async () => await queue.CountAsync(owner, CancellationToken.None) == 0, "the queue is drained");
        }

        private static PayloadBuilder Payload(string transaction, string account)
        {
            return Payloads.Example()
                .With("TxnId", transaction)
                .With("AccountId", account)
                .With("CurrencyAmount", "100.5");
        }

        private static async Task<string> ArchivedJsonAsync(Guid entry)
        {
            await using var connection = new Npgsql.NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new Npgsql.NpgsqlCommand(
                "SELECT \"Json\"::text FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                connection);
            command.Parameters.AddWithValue("guid", entry);

            return (string)(await command.ExecuteScalarAsync())!;
        }

        private static string Normalise(string json, string suffix)
        {
            using var reader = new JsonTextReader(new StringReader(json));
            reader.DateParseHandling = DateParseHandling.None;
            reader.FloatParseHandling = FloatParseHandling.Decimal;

            return Mask(JToken.ReadFrom(reader)).ToString(Formatting.Indented)
                .Replace($"same-{suffix}", "same-n")
                .Replace($"account-{suffix}", "account-n");
        }

        private static JToken Mask(JToken token)
        {
            switch (token)
            {
                case JObject jObject:
                {
                    var sorted = jObject.Properties().OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
                    jObject.RemoveAll();

                    foreach (var property in sorted)
                    {
                        jObject.Add(property);

                        if (volatileMembers.Contains(property.Name))
                        {
                            property.Value = "masked";
                        }
                        else
                        {
                            Mask(property.Value);
                        }
                    }

                    break;
                }
                case JArray array:
                {
                    foreach (var item in array)
                    {
                        Mask(item);
                    }

                    break;
                }
            }

            return token;
        }
    }
}