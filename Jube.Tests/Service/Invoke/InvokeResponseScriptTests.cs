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
using System.Runtime.CompilerServices;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Jube.Data.Poco;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Service.Invoke.Models;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeResponseScriptTests(InvokeModelFixture fixture, DatabaseFixture database)
        : IClassFixture<InvokeModelFixture>, IAsyncLifetime
    {
        private const string Json = "application/json";
        private const string Xml = "application/xml";
        private const string VendorJson = "application/vnd.vendor+json";
        private const string ModelRoute = "/api/Invoke/EntityAnalysisModel/";

        private const string ScriptCode = """
                                          using System;
                                          using System.Threading.Tasks;
                                          using System.Xml.Linq;
                                          using Newtonsoft.Json.Linq;
                                          using Jube.Engine.Attributes.Events;
                                          using Jube.Engine.EntityAnalysisModelInvoke.Context;
                                          using Jube.Engine.Interfaces;

                                          namespace Jube.Test.CompiledResponse
                                          {
                                              public class VendorResponse : IInlineScript
                                              {
                                                  [ResponseEvent]
                                                  public async Task<bool> ExecuteAsync(Context context)
                                                  {
                                                      var account = context.EntityAnalysisModelInstanceEntryPayload.Payload["AccountId"].AsString();
                                                      var reference = (string)context.ResponseJObject["EntityInstanceEntryId"];
                                                      var guid = (string)context.ResponseJObject["EntityAnalysisModelInstanceEntryGuid"];

                                                      switch (account)
                                                      {
                                                          case "throw":
                                                              throw new InvalidOperationException("scripted failure");
                                                          case "nothing":
                                                              return true;
                                                          case "false":
                                                              context.SetResponse("ignored", "text/plain");
                                                              return false;
                                                          case "badtype":
                                                              context.SetResponse("x", "not a media type");
                                                              return true;
                                                          case "big":
                                                              context.SetResponse(new byte[9 * 1024 * 1024], "application/octet-stream");
                                                              return true;
                                                      }

                                                      if (context.ResponseFormat == Jube.Dto.Options.PayloadFormat.Xml)
                                                      {
                                                          var document = new XDocument(new XElement("Decision",
                                                              new XAttribute("ref", reference),
                                                              new XAttribute("guid", guid),
                                                              new XElement("Account", account)));
                                                          context.SetResponse(document.ToString(SaveOptions.DisableFormatting), "application/vnd.vendor+xml; charset=utf-8");
                                                      }
                                                      else
                                                      {
                                                          var shaped = new JObject
                                                          {
                                                              ["ref"] = reference,
                                                              ["guid"] = guid,
                                                              ["account"] = account
                                                          };
                                                          context.SetResponse(shaped.ToString(Newtonsoft.Json.Formatting.None), "application/vnd.vendor+json");
                                                      }

                                                      await Task.CompletedTask;
                                                      return true;
                                                  }
                                              }
                                          }
                                          """;

        private static readonly ConditionalWeakTable<InvokeModelFixture, StrongBox<ModelScaffold?>> sharedJson = new();
        private static readonly ConditionalWeakTable<InvokeModelFixture, StrongBox<ModelScaffold?>> sharedXml = new();
        private static readonly SemaphoreSlim gate = new(1, 1);

        private ModelScaffold? jsonModel;
        private ModelScaffold? xmlModel;

        private ModelInvokeHost Api => fixture.Api;
        private ModelScaffold JsonModel => jsonModel.Required();
        private ModelScaffold XmlModel => xmlModel.Required();

        public async Task InitializeAsync()
        {
            await gate.WaitAsync();

            try
            {
                var json = sharedJson.GetOrCreateValue(fixture);
                json.Value ??= await BuildAsync(false);
                jsonModel = json.Value;

                var xml = sharedXml.GetOrCreateValue(fixture);
                xml.Value ??= await BuildAsync(true);
                xmlModel = xml.Value;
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

        private async Task<ModelScaffold> BuildAsync(bool xml)
        {
            var scaffold = await fixture.CreateIsolatedAsync(null, async created =>
            {
                if (xml)
                {
                    await ExecuteAsync(
                        "UPDATE \"EntityAnalysisModel\" SET \"EntryPayloadLocationTypeId\" = 2, " +
                        "\"EntryXPath\" = '/Transaction/TxnId', \"ReferenceDateXPath\" = '/Transaction/TxnDateTime' WHERE \"Id\" = @id",
                        ("id", created.ModelId));
                    await ExecuteAsync(
                        "UPDATE \"EntityAnalysisModelRequestXpath\" SET \"XPath\" = '/Transaction/' || regexp_replace(\"XPath\", '^\\$\\.', '') " +
                        "WHERE \"EntityAnalysisModelId\" = @id", ("id", created.ModelId));
                }

                await AddResponseScriptAsync(created);
            });

            await using var dbContext = database.GetDbContext();

            if (!await dbContext.RoleRegistryPermission.AnyAsync(w =>
                    w.RoleRegistryId == scaffold.RoleRegistryId && w.PermissionSpecificationId == 29))
            {
                await dbContext.InsertWithInt32IdentityAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    RoleRegistryId = scaffold.RoleRegistryId,
                    PermissionSpecificationId = 29,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            return scaffold;
        }

        private static async Task<NpgsqlConnection> OpenAsync()
        {
            var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);

            return connection;
        }

        private static async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = await OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            await command.ExecuteNonQueryAsync();
        }

        private static async Task AddResponseScriptAsync(ModelScaffold scaffold)
        {
            await using var connection = await OpenAsync();

            int templateId;

            await using (var insert = new NpgsqlCommand(
                             "INSERT INTO \"EntityAnalysisInlineScript\" (\"Code\",\"Dependency\",\"Name\",\"CreatedDate\",\"LanguageId\") " +
                             "VALUES (@code, '', @name, now() at time zone 'utc', 2) RETURNING \"Id\"", connection))
            {
                insert.Parameters.AddWithValue("code", ScriptCode);
                insert.Parameters.AddWithValue("name",
                    DatabaseFixture.Prefix + "ResponseScript" + Guid.NewGuid().ToString("N")[..8]);
                templateId = Convert.ToInt32(await insert.ExecuteScalarAsync());
            }

            var columns = new List<string>();

            await using (var read = new NpgsqlCommand(
                             "SELECT column_name FROM information_schema.columns WHERE table_name = 'EntityAnalysisModelInlineScript' " +
                             "AND column_name <> 'Id' ORDER BY ordinal_position", connection))
            await using (var reader = await read.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    columns.Add(reader.GetString(0));
                }
            }

            var select = string.Join(",", columns.Select(c => c switch
            {
                "EntityAnalysisInlineScriptId" => templateId.ToString(),
                "Name" => "'" + DatabaseFixture.Prefix + "ResponseScript'",
                "Guid" => "gen_random_uuid()",
                "Version" => "1",
                _ => "\"" + c + "\""
            }));

            int modelScriptId;

            await using (var clone = new NpgsqlCommand(
                             $"INSERT INTO \"EntityAnalysisModelInlineScript\" ({string.Join(",", columns.Select(c => "\"" + c + "\""))}) " +
                             $"SELECT {select} FROM \"EntityAnalysisModelInlineScript\" WHERE \"EntityAnalysisModelId\" = @id " +
                             "ORDER BY \"Id\" LIMIT 1 RETURNING \"Id\"", connection))
            {
                clone.Parameters.AddWithValue("id", scaffold.ModelId);
                modelScriptId = Convert.ToInt32(await clone.ExecuteScalarAsync());
            }

            await using var approve = new NpgsqlCommand(
                "INSERT INTO \"EntityApproval\" (\"TenantRegistryId\",\"EntityApprovalKindId\",\"EntityId\",\"EntityVersion\"," +
                "\"StateId\",\"CreatedDate\",\"CreatedUser\",\"Guid\") VALUES (@tenant, 7, @entity, 1, 1, now() at time zone 'utc', " +
                "'ZzTestChecker', gen_random_uuid())", connection);
            approve.Parameters.AddWithValue("tenant", scaffold.TenantRegistryId);
            approve.Parameters.AddWithValue("entity", modelScriptId);
            await approve.ExecuteNonQueryAsync();
        }

        private static byte[] XmlBody(PayloadBuilder payload)
        {
            using var document = JsonDocument.Parse(payload.ToBytes());
            var builder = new StringBuilder("<?xml version=\"1.0\" encoding=\"utf-8\"?><Transaction>");

            foreach (var property in document.RootElement.EnumerateObject())
            {
                builder.Append('<').Append(property.Name).Append('>')
                    .Append(SecurityElement.Escape(property.Value.GetString() ?? string.Empty))
                    .Append("</").Append(property.Name).Append('>');
            }

            return Encoding.UTF8.GetBytes(builder.Append("</Transaction>").ToString());
        }

        private Task<InvokeResponse> PostJsonAsync(string account, string segment = "")
        {
            return Api.SendAsync("POST", ModelRoute + JsonModel.ModelGuid + segment, JsonModel.UserName,
                Payloads.Example().With("AccountId", account).ToBytes(), Json);
        }

        private Task<InvokeResponse> PostXmlAsync(string account, string segment = "")
        {
            return Api.SendAsync("POST", ModelRoute + XmlModel.ModelGuid + segment, XmlModel.UserName,
                XmlBody(Payloads.Example().With("AccountId", account)), Xml);
        }

        [Fact]
        public async Task AResponseScriptReplacesTheJsonResponseWithTheVendorShapeAndContentTypeAsync()
        {
            var response = await PostJsonAsync("A-100");

            Assert.Equal(200, response.Status);
            Assert.Equal(VendorJson, response.ContentType);
            Assert.Equal("A-100", response.String("account"));
            Assert.Equal("0987654321", response.String("ref"));
            Assert.True(Guid.TryParse(response.String("guid"), out _));
            Assert.Equal(["ref", "guid", "account"], response.PropertyNames);
        }

        [Fact]
        public async Task AResponseScriptReplacesTheXmlResponseWithTheVendorXmlAsync()
        {
            var response = await PostXmlAsync("A-200");

            Assert.Equal(200, response.Status);
            Assert.StartsWith("application/vnd.vendor+xml", response.ContentType ?? string.Empty);

            var decision = XDocument.Parse(response.Body).Root!;
            Assert.Equal("Decision", decision.Name.LocalName);
            Assert.Equal("0987654321", decision.Attribute("ref")!.Value);
            Assert.Equal("A-200", decision.Element("Account")!.Value);
        }

        [Theory]
        [InlineData("throw")]
        [InlineData("nothing")]
        [InlineData("false")]
        [InlineData("badtype")]
        [InlineData("big")]
        public async Task AScriptThatCannotProduceAUsableResponseLeavesThePlatformJsonResponseAsync(string account)
        {
            var response = await PostJsonAsync(account);

            Assert.Equal(200, response.Status);
            Assert.Equal(Json, response.ContentType);
            Assert.Equal("0987654321", response.String("EntityInstanceEntryId"));
            Assert.Equal(account, response.PayloadField("AccountId"));
        }

        [Theory]
        [InlineData("throw")]
        [InlineData("nothing")]
        [InlineData("badtype")]
        public async Task AScriptThatCannotProduceAUsableResponseLeavesThePlatformXmlResponseAsync(string account)
        {
            var response = await PostXmlAsync(account);

            Assert.Equal(200, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
            Assert.Equal("Response", XDocument.Parse(response.Body).Root!.Name.LocalName);
        }

        [Fact]
        public async Task TheAsynchronousTokenIsThePlatformTokenAndTheCallbackCarriesTheScriptedBodyAsync()
        {
            var token = await PostJsonAsync("A-300", "/Async");

            Assert.Equal(200, token.Status);
            Assert.Equal(Json, token.ContentType);
            Assert.Equal(["entityAnalysisModelInstanceEntryGuid"], token.PropertyNames);

            var entryGuid = token.String("entityAnalysisModelInstanceEntryGuid");

            var callback = await Api.SendAsync("GET",
                $"/api/Invoke/EntityAnalysisModel/Callback/{entryGuid}?timeout=20000",
                JsonModel.UserName);

            Assert.Equal(200, callback.Status);
            Assert.Equal(VendorJson, callback.ContentType);
            Assert.Equal("A-300", callback.String("account"));
            Assert.Equal(entryGuid, callback.String("guid"));
        }

        [Fact]
        public async Task TheXmlCallbackCarriesTheScriptedXmlAndItsContentTypeAsync()
        {
            var token = await PostXmlAsync("A-400", "/Async");

            Assert.Equal(200, token.Status);
            Assert.StartsWith(Xml, token.ContentType ?? string.Empty);

            var entryGuid = XDocument.Parse(token.Body).Root!.Elements().Single().Value;

            var callback = await Api.SendAsync("GET",
                $"/api/Invoke/EntityAnalysisModel/Callback/{entryGuid}?timeout=20000",
                XmlModel.UserName);

            Assert.Equal(200, callback.Status);
            Assert.StartsWith("application/vnd.vendor+xml", callback.ContentType ?? string.Empty);
            Assert.Equal("A-400", XDocument.Parse(callback.Body).Root!.Element("Account")!.Value);
        }

        [Fact]
        public async Task ErrorsAreNeverPassedThroughTheResponseScriptAsync()
        {
            var json = await Api.SendAsync("POST", ModelRoute + JsonModel.ModelGuid, JsonModel.UserName,
                [.. "{not json"u8], Json);
            var xml = await Api.SendAsync("POST", ModelRoute + XmlModel.ModelGuid, XmlModel.UserName,
                [.. "<a>"u8], Xml);

            Assert.Equal(400, json.Status);
            Assert.Equal("\"Malformed JSON in POST body.\"", json.Body);
            Assert.Equal(400, xml.Status);
            Assert.Contains("Malformed XML in POST body.", xml.Body);
        }

        [Fact]
        public async Task TheArchiveKeepsThePlatformJsonWhateverTheScriptSentAsync()
        {
            var response = await PostJsonAsync("A-500");
            var entryGuid = Guid.Parse(response.String("guid")!);

            string? stored = null;

            for (var attempt = 0; attempt < 120 && stored == null; attempt++)
            {
                await using var connection = await OpenAsync();
                await using var command = new NpgsqlCommand(
                    "SELECT \"Json\"::text FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @g LIMIT 1",
                    connection);
                command.Parameters.AddWithValue("g", entryGuid);
                stored = await command.ExecuteScalarAsync() as string;

                if (stored == null)
                {
                    await Task.Delay(500);
                }
            }

            Assert.NotNull(stored);
            using var document = JsonDocument.Parse(stored!);
            var properties = document.RootElement.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).ToList();
            Assert.Contains("payload", properties);
            Assert.DoesNotContain("account", properties);
            Assert.DoesNotContain("ref", properties);
        }

        [Fact]
        public async Task ManyConcurrentInvocationsEachGetTheirOwnScriptedResponseAsync()
        {
            var accounts = Enumerable.Range(0, 30).Select(i => $"par-{i}").ToArray();

            var json = await Task.WhenAll(accounts.Select(a => PostJsonAsync(a)));
            var xml = await Task.WhenAll(accounts.Select(a => PostXmlAsync(a)));

            Assert.Equal(accounts, [.. json.Select(r => r.String("account")!)]);
            Assert.Equal(accounts, [.. xml.Select(r => XDocument.Parse(r.Body).Root!.Element("Account")!.Value)]);
        }
    }
}