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
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Repository.Models.Hold;
using Jube.Migrations.Branches.InlineScriptEvents;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.Service.Query.ArchiveKeyFields.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Service.Invoke.Models;
using Newtonsoft.Json.Linq;
using Npgsql;
using Xunit;
using Jube.Data.Helpers;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InlineScriptEventsDemonstrationSeedTests(InvokeModelFixture fixture, DatabaseFixture database)
        : IClassFixture<InvokeModelFixture>, IAsyncLifetime
    {
        private const string DeclineContent = "Declined by VelocityDecline. Call the number on the back of the card.";

        private static readonly Guid seededGuid = Guid.Parse(SeedInlineScriptEventsDemonstrationModel.ModelGuid);
        private static readonly ConditionalWeakTable<InvokeModelFixture, StrongBox<ModelScaffold?>> sharedScaffolds = new();
        private static readonly SemaphoreSlim gate = new(1, 1);

        private ModelScaffold? model;

        private ModelScaffold Model => model.Required();

        public async Task InitializeAsync()
        {
            await gate.WaitAsync();

            try
            {
                var shared = sharedScaffolds.GetOrCreateValue(fixture);

                if (shared.Value == null)
                {
                    await ApplySeedAsync();

                    shared.Value = await fixture.CreateIsolatedAsync(new ModelScaffoldOptions
                    {
                        SourceModelId = await SeededModelIdAsync(),
                        ModelGuid = null
                    });
                }

                model = shared.Value;
            }
            finally
            {
                gate.Release();
            }
        }

        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }

        [Fact]
        public async Task TheSeedRegistersEveryExampleOnTheDemonstrationModelApprovedAsync()
        {
            var examples = SeedInlineScriptEventsDemonstrationModel.Examples();
            var modelId = await SeededModelIdAsync();

            Assert.Equal(29, examples.Count);
            Assert.All(examples, example => Assert.StartsWith(
                SeedInlineScriptEventsDemonstrationModel.ScriptNamePrefix, example.Name, StringComparison.Ordinal));
            Assert.All(examples, example => Assert.InRange(example.Description.Length, 20, 500));

            Assert.Equal(examples.Count, await CountAsync(
                """
                SELECT count(*) FROM "EntityAnalysisModelInlineScript" r
                JOIN "EntityAnalysisInlineScript" s ON s."Id" = r."EntityAnalysisInlineScriptId" AND s."Name" = r."Name"
                    AND s."LanguageId" = 2
                JOIN "EntityApproval" a ON a."EntityApprovalKindId" = 7 AND a."EntityId" = r."Id" AND a."StateId" = 1
                WHERE r."EntityAnalysisModelId" = @model AND r."Active" = 1 AND coalesce(r."Deleted", 0) = 0
                """, ("model", modelId)));

            foreach (var name in examples.Select(e => e.Name))
            {
                Assert.Equal(1, await CountAsync(
                    "SELECT count(*) FROM \"EntityAnalysisInlineScript\" WHERE \"Name\" = @name",
                    ("name", name)));
            }
        }

        [Theory]
        [InlineData("EntityAnalysisModelRequestXpath", 6, 16)]
        [InlineData("EntityAnalysisModelInlineFunction", 8, 1)]
        [InlineData("EntityAnalysisModelGatewayRule", 9, 1)]
        [InlineData("EntityAnalysisModelSanction", 10, 1)]
        [InlineData("EntityAnalysisModelAbstractionRule", 11, 3)]
        [InlineData("EntityAnalysisModelAbstractionCalculation", 12, 1)]
        [InlineData("EntityAnalysisModelTtlCounter", 13, 1)]
        [InlineData("EntityAnalysisModelHttpAdaptation", 14, 1)]
        [InlineData("EntityAnalysisModelActivationRule", 16, 3)]
        [InlineData("EntityAnalysisModelResponseElevationRange", 19, 2)]
        [InlineData("EntityAnalysisModelSvirfd", 21, 1)]
        public async Task TheSeedCreatesTheItemsTheExamplesHookApprovedAsync(string table, int kind, int expected)
        {
            Assert.Equal(expected, await CountAsync(
                $"""
                 SELECT count(*) FROM "{table}" r
                 JOIN "EntityApproval" a ON a."EntityApprovalKindId" = {kind} AND a."EntityId" = r."Id" AND a."StateId" = 1
                 WHERE r."EntityAnalysisModelId" = @model AND r."Active" = 1 AND coalesce(r."Deleted", 0) = 0
                   AND r."CreatedUser" = 'Administrator'
                 """, ("model", await SeededModelIdAsync())));
        }

        [Fact]
        public async Task TheSeedGivesTheModelAnApprovalACaseWorkflowAndTheAdministratorRoleAsync()
        {
            var modelId = await SeededModelIdAsync();

            Assert.Equal(1, await CountAsync(
                "SELECT count(*) FROM \"EntityApproval\" WHERE \"EntityApprovalKindId\" = 1 AND \"EntityId\" = @model AND \"StateId\" = 1",
                ("model", modelId)));

            Assert.Equal(1, await CountAsync(
                """
                SELECT count(*) FROM "CaseWorkflow" w
                JOIN "CaseWorkflowStatus" s ON s."CaseWorkflowId" = w."Id"
                JOIN "CaseWorkflowRole" wr ON wr."CaseWorkflowGuid" = w."Guid"
                JOIN "CaseWorkflowStatusRole" sr ON sr."CaseWorkflowStatusGuid" = s."Guid"
                JOIN "EntityAnalysisModelActivationRule" r ON r."CaseWorkflowGuid" = w."Guid"
                    AND r."CaseWorkflowStatusGuid" = s."Guid" AND r."CaseKey" = 'CustomerGroupId'
                WHERE w."EntityAnalysisModelId" = @model AND r."EntityAnalysisModelId" = @model
                """, ("model", modelId)));

            Assert.Equal(1, await CountAsync(
                """
                SELECT count(*) FROM "EntityAnalysisModelRole" mr
                JOIN "EntityAnalysisModel" m ON m."Guid" = mr."EntityAnalysisModelGuid"
                JOIN "RoleRegistry" r ON r."Guid" = mr."RoleRegistryGuid" AND r."Name" = 'Administrator'
                    AND r."TenantRegistryId" = m."TenantRegistryId"
                WHERE m."Id" = @model
                """, ("model", modelId)));
        }

        [Fact]
        public async Task TheSeedAppliedAgainAddsNothingAsync()
        {
            const string census = """
                                  SELECT (SELECT count(*) FROM "EntityAnalysisInlineScript" WHERE "Name" LIKE 'Event example: %')
                                       + (SELECT count(*) FROM "EntityAnalysisModelInlineScript" WHERE "EntityAnalysisModelId" = @model)
                                       + (SELECT count(*) FROM "EntityAnalysisModelRequestXpath" WHERE "EntityAnalysisModelId" = @model)
                                       + (SELECT count(*) FROM "EntityAnalysisModelActivationRule" WHERE "EntityAnalysisModelId" = @model)
                                       + (SELECT count(*) FROM "CaseWorkflow" WHERE "EntityAnalysisModelId" = @model)
                                       + (SELECT count(*) FROM "EntityAnalysisModel" WHERE "Guid" = @guid)
                                  """;

            var modelId = await SeededModelIdAsync();
            var before = await CountAsync(census, ("model", modelId), ("guid", seededGuid));

            await ApplySeedAsync();

            Assert.Equal(before, await CountAsync(census, ("model", modelId), ("guid", seededGuid)));
            Assert.Equal(modelId, await SeededModelIdAsync());
        }

        [Fact]
        public async Task ALargePaymentIsDeclinedByTheNamedRuleAndRaisesACaseOnTheScriptPropertyAsync()
        {
            var group = Group();

            var response = await fixture.Api.InvokeAsync(Model, Request(group, 2500));
            var guid = response.String("EntityAnalysisModelInstanceEntryGuid")!;

            Assert.Equal(200, response.Status);
            Assert.Equal(6, response.ResponseElevationValue);
            Assert.Equal("Decline", response.String("ResponseElevation", "Name"));
            Assert.Equal(DeclineContent, response.String("ResponseElevation", "Content"));
            Assert.Equal("https://example.com/declined", response.String("ResponseElevation", "Redirect"));
            Assert.Contains("CustomerGroupReview", response.ActivatedRules);
            Assert.Contains("VelocityDecline", response.ActivatedRules);
            Assert.Equal("USD", response.PayloadField("Currency"));
            Assert.Equal("CustomerGroupId", response.String("CreateCase", "CaseKey"));
            Assert.Equal(group, response.String("CreateCase", "CaseKeyValue"));
            Assert.NotEqual("0.01", response.String("HttpAdaptation", "DeviceRisk"));

            var archive = JObject.Parse((await WaitAsync(() => ArchiveJsonAsync(guid)))!);
            var text = archive.ToString();

            Assert.Contains(group, text, StringComparison.Ordinal);
            Assert.Contains("CustomerGroupId", text, StringComparison.Ordinal);
            Assert.Contains("2026.11", text, StringComparison.Ordinal);
            Assert.Contains("GatewayMilliseconds", text, StringComparison.Ordinal);
            Assert.NotNull(archive[ResponseHoldJson.Key]);

            Assert.Equal(1, await WaitForCountAsync(
                "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"Key\" = 'CustomerGroupId' AND \"KeyValueString\" = @value",
                ("guid", Guid.Parse(guid)), ("value", group)));

            Assert.Equal(1, await WaitForCountAsync(
                "SELECT count(*) FROM \"Case\" WHERE \"CaseKey\" = 'CustomerGroupId' AND \"CaseKeyValue\" = @value",
                ("value", group)));

            await using var dbContext = database.GetDbContext();

            var resolution = await new ArchiveKeyFieldResolver(dbContext).ResolveAsync(Model.ModelId,
                "CustomerGroupId", group);

            Assert.Equal(ArchiveKeyResolutionState.Resolved, resolution.State);
        }

        [Fact]
        public async Task AStaffAccountIsNotDeclinedAndRaisesNoCaseAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, Request(Group(), 2500, "Staff"));

            Assert.Equal(200, response.Status);
            Assert.DoesNotContain("VelocityDecline", response.ActivatedRules);
            Assert.Contains("CustomerGroupReview", response.ActivatedRules);
            Assert.Equal(2, response.ResponseElevationValue);
            Assert.Equal("Review", response.String("ResponseElevation", "Name"));
            Assert.Null(response.Find("CreateCase", "CaseKey"));
        }

        [Fact]
        public async Task ASmallPaymentIsScoredLocallyAndIsNotHeldAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, Request(Group(), 4.5));
            var guid = response.String("EntityAnalysisModelInstanceEntryGuid")!;

            Assert.Equal(200, response.Status);
            Assert.Equal("0.01", response.String("HttpAdaptation", "DeviceRisk"));
            Assert.Equal("Review", response.String("ResponseElevation", "Name"));
            Assert.Equal("Held for review", response.String("ResponseElevation", "Content"));

            var archive = JObject.Parse((await WaitAsync(() => ArchiveJsonAsync(guid)))!);

            Assert.Null(archive[ResponseHoldJson.Key]);
        }

        [Fact]
        public async Task AnInternalTransferIsNotScoredAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, Request(Group(), 2500, channel: "Internal"));

            Assert.Equal(200, response.Status);
            Assert.Empty(response.ActivatedRules);
            Assert.Equal(0, response.ResponseElevationValue);
        }

        [Fact]
        public async Task ARequestInAnEnvelopeIsUnwrappedBeforeItIsParsedAsync()
        {
            var group = Group();
            var inner = Encoding.UTF8.GetString(Request(group, 2500));
            var body = Encoding.UTF8.GetBytes("{\"envelope\":{\"body\":" + inner + "}}");

            var response = await fixture.Api.InvokeAsync(Model, body);

            Assert.Equal(200, response.Status);
            Assert.Equal($"{group}-000123", response.PayloadField("AccountId"));
            Assert.Equal(DeclineContent, response.String("ResponseElevation", "Content"));
        }

        private static string Group()
        {
            return "G" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        }

        private static byte[] Request(string group, double amount, string accountType = "Personal",
            string channel = "CardNotPresent")
        {
            return Encoding.UTF8.GetBytes($$"""
                                            {
                                              "TxnId": "{{Guid.NewGuid():N}}",
                                              "TxnDateTime": "{{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ}}",
                                              "AccountId": "{{group}}-000123",
                                              "AccountType": "{{accountType}}",
                                              "Currency": "usd",
                                              "CurrencyAmount": {{amount.ToString(CultureInfo.InvariantCulture)}},
                                              "Channel": "{{channel}}",
                                              "Trusted": false,
                                              "IP": "10.1.2.3",
                                              "BusinessName": "Robert Mugabe Trading Limited",
                                              "PrecomputedScore": 0.42,
                                              "RelationshipManagerEmail": "manager@example.com",
                                              "Region": "EMEA",
                                              "AccountLatitude": 51.5074,
                                              "AccountLongitude": -0.1278
                                            }
                                            """);
        }

        private static async Task ApplySeedAsync()
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await connection.OpenAsync();

            await using var transaction = await connection.BeginTransactionAsync();

            foreach (var statement in SeedInlineScriptEventsDemonstrationModel.BuildSql())
            {
                await using var command = new NpgsqlCommand(statement, connection, transaction);
                await command.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }

        private static async Task<int> SeededModelIdAsync()
        {
            return (int)await CountAsync(
                "SELECT \"Id\" FROM \"EntityAnalysisModel\" WHERE \"Guid\" = @guid AND coalesce(\"Deleted\", 0) = 0",
                ("guid", seededGuid));
        }

        private static async Task<string?> ArchiveJsonAsync(string guid)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "SELECT \"Json\"::text FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                connection);
            command.Parameters.AddWithValue("guid", Guid.Parse(guid));

            return await command.ExecuteScalarAsync() as string;
        }

        private static async Task<T?> WaitAsync<T>(Func<Task<T?>> read) where T : class
        {
            var deadline = DateTime.UtcNow.AddSeconds(90);

            while (DateTime.UtcNow < deadline)
            {
                if (await read() is { } value)
                {
                    return value;
                }

                await Task.Delay(500);
            }

            return await read();
        }

        private static async Task<long> WaitForCountAsync(string sql, params (string Name, object Value)[] parameters)
        {
            var deadline = DateTime.UtcNow.AddSeconds(90);

            while (DateTime.UtcNow < deadline)
            {
                if (await CountAsync(sql, parameters) is var count and > 0)
                {
                    return count;
                }

                await Task.Delay(500);
            }

            return await CountAsync(sql, parameters);
        }

        private static async Task<long> CountAsync(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        }
    }
}
