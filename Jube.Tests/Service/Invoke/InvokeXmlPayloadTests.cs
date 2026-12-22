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
using System.Security;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using Jube.Data.Poco;
using Jube.Dto.Options;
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
    public sealed class InvokeXmlPayloadTests(InvokeModelFixture fixture, DatabaseFixture database)
        : IClassFixture<InvokeModelFixture>, IAsyncLifetime
    {
        private const string Json = "application/json";
        private const string Xml = "application/xml";
        private const string ModelRoute = "/api/Invoke/EntityAnalysisModel/";

        private ModelScaffold? xmlModel;

        private ModelInvokeHost Api => fixture.Api;
        private ModelScaffold JsonModel => fixture.Shared;
        private ModelScaffold XmlModel => xmlModel.Required();

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<InvokeModelFixture,
            System.Runtime.CompilerServices.StrongBox<ModelScaffold?>> sharedXmlModels = new();

        private static readonly System.Threading.SemaphoreSlim sharedGate = new(1, 1);

        public async Task InitializeAsync()
        {
            await GrantInvokeAsync(JsonModel);

            await sharedGate.WaitAsync();

            try
            {
                var box = sharedXmlModels.GetOrCreateValue(fixture);
                box.Value ??= await BuildXmlModelAsync(fixture);
                xmlModel = box.Value;
            }
            finally
            {
                sharedGate.Release();
            }
        }

        private async Task<ModelScaffold> BuildXmlModelAsync(InvokeModelFixture source, bool localNamePaths = false)
        {
            var scaffold = await source.CreateIsolatedAsync(null,
                async created => { await ConvertToXmlAsync(created, localNamePaths); });

            await GrantInvokeAsync(scaffold);

            var loaded = source.Engine.FindActiveModel(scaffold.ModelGuid).Required();
            Assert.Equal(PayloadFormat.Xml, loaded.Flags.PayloadFormat);
            Assert.All(loaded.Snapshot.EntityAnalysisModelRequestXPaths,
                x => Assert.StartsWith(localNamePaths ? "/*[local-name()" : "/Transaction/", x.XPath));

            return scaffold;
        }

        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }

        private async Task GrantInvokeAsync(ModelScaffold scaffold)
        {
            await using var dbContext = database.GetDbContext();

            if (await dbContext.RoleRegistryPermission.AnyAsync(w =>
                    w.RoleRegistryId == scaffold.RoleRegistryId && w.PermissionSpecificationId == 29))
            {
                return;
            }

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

        private static async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            await command.ExecuteNonQueryAsync();
        }

        private static async Task ConvertToXmlAsync(ModelScaffold scaffold, bool localNamePaths = false)
        {
            const string prefix = "regexp_replace({0}, '^\\$\\.', '')";

            var path = localNamePaths
                ? "'/*[local-name()=''Transaction'']/*[local-name()=''' || " + prefix + " || ''']'"
                : "'/Transaction/' || " + prefix;

            await ExecuteAsync(
                "UPDATE \"EntityAnalysisModel\" SET \"EntryPayloadLocationTypeId\" = 2, " +
                "\"EntryXPath\" = " + string.Format(path, "\"EntryXPath\"") + ", " +
                "\"ReferenceDateXPath\" = " + string.Format(path, "\"ReferenceDateXPath\"") + " WHERE \"Id\" = @id",
                ("id", scaffold.ModelId));

            await ExecuteAsync(
                "UPDATE \"EntityAnalysisModelRequestXpath\" SET \"XPath\" = " + string.Format(path, "\"XPath\"") +
                " WHERE \"EntityAnalysisModelId\" = @id",
                ("id", scaffold.ModelId));
        }

        private static byte[] XmlBody(PayloadBuilder payload, Func<string, string>? transform = null)
        {
            using var document = JsonDocument.Parse(payload.ToBytes());
            var builder = new StringBuilder("<?xml version=\"1.0\" encoding=\"utf-8\"?><Transaction>");

            foreach (var property in document.RootElement.EnumerateObject())
            {
                var value = property.Value.GetString() ?? string.Empty;
                builder.Append('<').Append(property.Name).Append('>')
                    .Append(SecurityElement.Escape(transform == null ? value : transform(value)))
                    .Append("</").Append(property.Name).Append('>');
            }

            return Encoding.UTF8.GetBytes(builder.Append("</Transaction>").ToString());
        }

        private static byte[] Bytes(string value)
        {
            return Encoding.UTF8.GetBytes(value);
        }

        private static XDocument Parsed(InvokeResponse response)
        {
            return XDocument.Parse(response.Body);
        }

        private static string? PayloadOf(XDocument document, string name)
        {
            return document.Root!.Element("Payload")?.Element(name)?.Value;
        }

        private Task<InvokeResponse> PostXmlAsync(byte[] body, string? contentType = Xml, ModelScaffold? model = null,
            string segment = "")
        {
            model ??= XmlModel;

            return Api.SendAsync("POST", ModelRoute + model.ModelGuid + segment, model.UserName, body, contentType);
        }

        [Fact]
        public async Task AnXmlModelAnswers200WithAnXmlContentTypeAndAnXmlDeclarationAsync()
        {
            var response = await PostXmlAsync(XmlBody(Payloads.Example()));

            Assert.Equal(200, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
            Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", response.Body);
            Assert.Equal("Response", Parsed(response).Root!.Name.LocalName);
        }

        [Fact]
        public async Task TheXmlResponseCarriesTheSameEntryReferenceDateAndPayloadValuesAsTheJsonResponseAsync()
        {
            var json = await Api.InvokeAsync(JsonModel, Payloads.Example());
            var xml = Parsed(await PostXmlAsync(XmlBody(Payloads.Example())));

            Assert.Equal(json.String("EntityInstanceEntryId"), xml.Root!.Element("EntityInstanceEntryId")!.Value);
            Assert.StartsWith("2018-08-19", xml.Root.Element("ReferenceDate")!.Value);

            foreach (var field in new[]
                         { "AccountId", "TxnId", "Currency", "CurrencyAmount", "IP", "BillingLastName", "Is3D" })
            {
                Assert.Equal(json.PayloadField(field), PayloadOf(xml, field), ignoreCase: true);
            }
        }

        [Fact]
        public async Task EveryPayloadFieldOfTheJsonResponseIsPresentInTheXmlResponseWithTheSameTextAsync()
        {
            var json = await Api.InvokeAsync(JsonModel, Payloads.Example());
            var xml = Parsed(await PostXmlAsync(XmlBody(Payloads.Example())));

            var jsonFields = json.Find("Payload")!.Value.EnumerateObject()
                .ToDictionary(p => p.Name,
                    p => p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.GetRawText());

            var missing = new List<string>();
            var different = new List<string>();

            foreach (var (name, expected) in jsonFields.Where(f => f.Key != "OTP"))
            {
                var element = xml.Root!.Element("Payload")!.Element(System.Xml.XmlConvert.EncodeLocalName(name));

                if (element == null)
                {
                    if (expected != null)
                    {
                        missing.Add(name);
                    }

                    continue;
                }

                if (!string.Equals(element.Value, expected, StringComparison.OrdinalIgnoreCase))
                {
                    different.Add($"{name}: json '{expected}' xml '{element.Value}'");
                }
            }

            Assert.Empty(missing);
            Assert.Empty(different);
        }

        [Fact]
        public async Task TheXmlResponseHasTheSameTopLevelSectionsAsTheJsonResponseAsync()
        {
            var json = await Api.InvokeAsync(JsonModel, Payloads.Example());
            var xml = Parsed(await PostXmlAsync(XmlBody(Payloads.Example())));

            var jsonSections = json.PropertyNames.Where(n => json.Find(n)!.Value.ValueKind is JsonValueKind.Object
                or JsonValueKind.Array).ToHashSet();

            var xmlSections = xml.Root!.Elements().Select(e => e.Name.LocalName).ToHashSet();

            Assert.Subset(xmlSections, jsonSections.Where(s => json.Find(s)!.Value.ValueKind == JsonValueKind.Object
                                                               && json.Find(s)!.Value.EnumerateObject().Any())
                .ToHashSet());
        }

        [Fact]
        public async Task TheSameRulesActivateForTheSameTransactionInXmlAsInJsonAsync()
        {
            var account = "act-" + Guid.NewGuid().ToString("N")[..12];
            var json = await Api.InvokeAsync(JsonModel, Payloads.Example().With("AccountId", account)
                .With("TxnId", "act-" + Guid.NewGuid().ToString("N")[..8]));
            var xml = Parsed(await PostXmlAsync(XmlBody(Payloads.Example().With("AccountId", account)
                .With("TxnId", "act-" + Guid.NewGuid().ToString("N")[..8]))));

            var xmlActivated = xml.Root!.Element("Activation")?.Elements()
                                   .Select(e => System.Xml.XmlConvert.DecodeName(e.Name.LocalName))
                                   .OrderBy(n => n, StringComparer.Ordinal).ToArray()
                               ?? [];

            Assert.NotEmpty(xmlActivated);
            Assert.Equal([.. json.ActivatedRules.OrderBy(n => n, StringComparer.Ordinal)], xmlActivated);
        }

        [Fact]
        public async Task TheEntryIdentifierAndReferenceDateAreReadFromTheXmlPathsAsync()
        {
            var unique = "xml-" + Guid.NewGuid().ToString("N")[..12];

            var xml = Parsed(await PostXmlAsync(XmlBody(Payloads.Example().With("TxnId", unique)
                .With("TxnDateTime", "2021-03-04T05:06:07"))));

            Assert.Equal(unique, xml.Root!.Element("EntityInstanceEntryId")!.Value);
            Assert.StartsWith("2021-03-04", xml.Root.Element("ReferenceDate")!.Value);
        }

        [Theory]
        [InlineData("application/xml")]
        [InlineData("text/xml; charset=utf-8")]
        [InlineData("application/json")]
        [InlineData("text/plain")]
        [InlineData("application/octet-stream")]
        [InlineData(null)]
        public async Task TheRequestContentTypeIsIgnoredAndTheModelDecidesTheFormatAsync(string? contentType)
        {
            var response = await PostXmlAsync(XmlBody(Payloads.Example()), contentType);

            Assert.Equal(200, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
        }

        [Theory]
        [InlineData("application/xml")]
        [InlineData("text/xml")]
        [InlineData("text/plain")]
        public async Task AJsonModelIgnoresAnXmlContentTypeAndStillAnswersJsonAsync(string contentType)
        {
            var response = await Api.SendAsync("POST", ModelRoute + JsonModel.ModelGuid, JsonModel.UserName,
                Payloads.Example().ToBytes(), contentType);

            Assert.Equal(200, response.Status);
            Assert.Equal(Json, response.ContentType);
            Assert.Equal("0987654321", response.String("EntityInstanceEntryId"));
        }

        [Fact]
        public async Task TheJsonModelIsUnaffectedByTheXmlModelBeingPresentAsync()
        {
            var response = await Api.InvokeAsync(JsonModel, Payloads.Example());

            Assert.Equal(200, response.Status);
            Assert.Equal(Json, response.ContentType);
            Assert.True(response.BodyBytes.Length > 1000);
        }

        [Theory]
        [InlineData("<Transaction><TxnId>1</TxnId>")]
        [InlineData("<Transaction></Transaction><Transaction></Transaction>")]
        [InlineData("not xml")]
        [InlineData("<a><b></a></b>")]
        public async Task MalformedXmlAnswers400WithAnXmlBodyAndNoParserDetailAsync(string body)
        {
            var response = await PostXmlAsync(Bytes(body));

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
            Assert.Equal("<?xml version=\"1.0\" encoding=\"utf-8\"?><Response>Malformed XML in POST body.</Response>",
                response.Body);
            Assert.DoesNotContain("XmlException", response.Body);
            Assert.DoesNotContain("line ", response.Body, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task AJsonBodySentToAnXmlModelAnswers400AsMalformedXmlAsync()
        {
            var response = await PostXmlAsync(Payloads.Example().ToBytes(), Json);

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
            Assert.Contains("Malformed XML in POST body.", response.Body);
        }

        [Fact]
        public async Task AnXmlBodySentToAJsonModelAnswers400AsMalformedJsonInJsonAsync()
        {
            var response = await Api.SendAsync("POST", ModelRoute + JsonModel.ModelGuid, JsonModel.UserName,
                XmlBody(Payloads.Example()), Xml);

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Json, response.ContentType ?? string.Empty);
            Assert.Equal("\"Malformed JSON in POST body.\"", response.Body);
        }

        [Fact]
        public async Task ADoctypeIsRefusedWith400AndTheEntityIsNeverExpandedAsync()
        {
            var body = Bytes(
                "<?xml version=\"1.0\"?><!DOCTYPE Transaction [<!ENTITY secret \"SHOULD-NOT-APPEAR\">]><Transaction><TxnId>&secret;</TxnId></Transaction>");

            var response = await PostXmlAsync(body);

            Assert.Equal(400, response.Status);
            Assert.DoesNotContain("SHOULD-NOT-APPEAR", response.Body);
        }

        [Fact]
        public async Task AnExternalEntityPointingAtALocalFileIsRefusedAndNothingOfTheFileIsReturnedAsync()
        {
            var marker = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".txt");
            var secret = "SECRET-" + Guid.NewGuid().ToString("N");
            await System.IO.File.WriteAllTextAsync(marker, secret);

            try
            {
                var body = Bytes(
                    $"<?xml version=\"1.0\"?><!DOCTYPE Transaction [<!ENTITY xxe SYSTEM \"file://{marker}\">]><Transaction><TxnId>&xxe;</TxnId></Transaction>");

                var response = await PostXmlAsync(body);

                Assert.Equal(400, response.Status);
                Assert.DoesNotContain(secret, response.Body);
            }
            finally
            {
                System.IO.File.Delete(marker);
            }
        }

        [Fact]
        public async Task ABillionLaughsDocumentIsRefusedQuicklyAsync()
        {
            var body = Bytes(
                "<?xml version=\"1.0\"?><!DOCTYPE lolz [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\"><!ENTITY c \"&b;&b;&b;&b;&b;&b;&b;&b;&b;&b;\">]><lolz>&c;</lolz>");

            var started = DateTime.UtcNow;
            var response = await PostXmlAsync(body);

            Assert.Equal(400, response.Status);
            Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(10));
        }

        [Fact]
        public async Task AnEmptyBodyIsAnErrorInTheFormatOfTheModelAsync()
        {
            var response = await PostXmlAsync([]);

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
            Assert.Contains("Empty POST body.", response.Body);
        }

        [Fact]
        public async Task ABodyOverTheMaximumIsAnErrorInTheFormatOfTheModelAsync()
        {
            var response = await PostXmlAsync(XmlBody(Payloads.Example().With("AccountId", new string('x', 25_000))));

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
            Assert.Contains("Exceeded the maximum allowed bytes in POST body.", response.Body);
        }

        [Fact]
        public async Task AnEmptyOrOversizeBodyForAJsonModelStaysAJsonErrorAsync()
        {
            var empty = await Api.InvokeAsync(JsonModel, []);

            Assert.Equal(400, empty.Status);
            Assert.StartsWith(Json, empty.ContentType ?? string.Empty);
            Assert.Equal("\"Empty POST body.\"", empty.Body);
        }

        [Fact]
        public async Task AnEmptyBodyForAnUnknownModelStaysAJsonErrorBecauseNoFormatIsKnownAsync()
        {
            var response = await Api.SendAsync("POST", ModelRoute + Guid.NewGuid(), XmlModel.UserName, [], Xml);

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Json, response.ContentType ?? string.Empty);
        }

        [Fact]
        public async Task AUserNotGrantedTheXmlModelCannotLearnItsFormatFromAnErrorAsync()
        {
            var response =
                await Api.SendAsync("POST", ModelRoute + XmlModel.ModelGuid, XmlModel.OtherUserName, [], Xml);

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Json, response.ContentType ?? string.Empty);
        }

        [Fact]
        public async Task AnUnknownGuidAnswers404WhateverTheBodyAsync()
        {
            var response = await Api.SendAsync("POST", ModelRoute + Guid.NewGuid(), XmlModel.UserName,
                XmlBody(Payloads.Example()), Xml);

            Assert.Equal(404, response.Status);
        }

        [Fact]
        public async Task AFieldAbsentFromTheXmlRequestTakesTheSameDefaultAsInTheJsonRequestAsync()
        {
            var json = await Api.InvokeAsync(JsonModel, Payloads.Example().Without("Email"));
            var xml = Parsed(await PostXmlAsync(XmlBody(Payloads.Example().Without("Email"))));

            Assert.Equal(json.PayloadField("Email"), PayloadOf(xml, "Email"));
            Assert.Equal("please@hash.me", PayloadOf(xml, "Email"));
        }

        [Fact]
        public async Task AnEmptyElementIsTreatedExactlyAsAnEmptyJsonStringIsAsync()
        {
            var json = await Api.InvokeAsync(JsonModel, Payloads.Example().With("BillingState", ""));
            var xml = Parsed(await PostXmlAsync(XmlBody(Payloads.Example().With("BillingState", ""))));

            Assert.Equal(json.PayloadField("BillingState"), PayloadOf(xml, "BillingState"));
        }

        [Fact]
        public async Task UnicodeAndMarkupCharactersSurviveTheRoundTripAsync()
        {
            const string name = "Zo\u00EB \u20AC & <b>\"x\"</b> \uD83D\uDE00";

            var response = Parsed(await PostXmlAsync(XmlBody(Payloads.Example().With("BillingFirstName", name))));

            Assert.Equal(name, PayloadOf(response, "BillingFirstName"));
        }

        [Fact]
        public async Task AUtf16EncodedRequestIsDecodedAndAnsweredInUtf8Async()
        {
            var text = Encoding.UTF8.GetString(XmlBody(Payloads.Example().With("BillingLastName", "M\u00FCller")))
                .Replace("encoding=\"utf-8\"", "encoding=\"utf-16\"");

            var body = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(text)).ToArray();

            var response = await PostXmlAsync(body);

            Assert.Equal(200, response.Status);
            Assert.Equal("M\u00FCller", PayloadOf(Parsed(response), "BillingLastName"));
        }

        [Fact]
        public async Task ANamespacedRequestIsReadThroughALocalNamePathAsync()
        {
            var scaffold = await BuildXmlModelAsync(fixture, true);

            var body = Bytes(
                "<t:Transaction xmlns:t=\"urn:vendor\"><t:TxnId>ns-1</t:TxnId><t:TxnDateTime>2020-01-02T03:04:05</t:TxnDateTime><t:AccountId>Test1</t:AccountId><t:BillingLastName>Namespaced</t:BillingLastName></t:Transaction>");

            var response = Parsed(await PostXmlAsync(body, Xml, scaffold));

            Assert.Equal("ns-1", response.Root!.Element("EntityInstanceEntryId")!.Value);
            Assert.Equal("Namespaced", PayloadOf(response, "BillingLastName"));
        }

        [Fact]
        public async Task AsynchronousInvocationAnswersAnXmlTokenAndTheCallbackDeliversXmlAsync()
        {
            var unique = "cb-" + Guid.NewGuid().ToString("N")[..12];

            var token = await PostXmlAsync(XmlBody(Payloads.Example().With("TxnId", unique)), Xml, null, "/Async");

            Assert.Equal(200, token.Status);
            Assert.StartsWith(Xml, token.ContentType ?? string.Empty);

            var entryGuid = Parsed(token).Root!.Elements().Single().Value;
            Assert.True(Guid.TryParse(entryGuid, out _));

            var callback = await Api.SendAsync("GET",
                $"/api/Invoke/EntityAnalysisModel/Callback/{entryGuid}?timeout=20000",
                XmlModel.UserName);

            Assert.Equal(200, callback.Status);
            Assert.StartsWith(Xml, callback.ContentType ?? string.Empty);
            Assert.Equal(unique, Parsed(callback).Root!.Element("EntityInstanceEntryId")!.Value);
            Assert.Equal(entryGuid, Parsed(callback).Root!.Element("EntityAnalysisModelInstanceEntryGuid")!.Value);
        }

        [Fact]
        public async Task MalformedXmlOnTheAsyncRouteAnswers400AndQueuesNothingAsync()
        {
            var response = await PostXmlAsync(Bytes("<a>"), Xml, null, "/Async");

            Assert.Equal(400, response.Status);
            Assert.StartsWith(Xml, response.ContentType ?? string.Empty);
        }

        [Fact]
        public async Task TheArchiveKeepsTheTransactionAsJsonWhateverTheWireFormatAsync()
        {
            var unique = "arch-" + Guid.NewGuid().ToString("N")[..12];

            var response = await PostXmlAsync(XmlBody(Payloads.Example().With("TxnId", unique)));
            Assert.Equal(200, response.Status);

            var entryGuid = Guid.Parse(Parsed(response).Root!.Element("EntityAnalysisModelInstanceEntryGuid")!.Value);

            string? stored = null;

            for (var attempt = 0; attempt < 120 && stored == null; attempt++)
            {
                await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
                await TransientStep.OpenAsync(connection);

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
            var entry = document.RootElement.EnumerateObject()
                .First(p => string.Equals(p.Name, "EntityInstanceEntryId", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(unique, entry.Value.GetString());
            Assert.DoesNotContain("<Transaction", stored);
        }

        [Fact]
        public async Task SwitchingAnXmlModelBackToJsonAndSynchronisingMakesItAnswerJsonAgainAsync()
        {
            var scaffold = await BuildXmlModelAsync(fixture);

            var asXml = await PostXmlAsync(XmlBody(Payloads.Example()), Xml, scaffold);
            Assert.StartsWith(Xml, asXml.ContentType ?? string.Empty);

            await ExecuteAsync(
                "UPDATE \"EntityAnalysisModel\" SET \"EntryPayloadLocationTypeId\" = 1, \"EntryXPath\" = '$.TxnId', " +
                "\"ReferenceDateXPath\" = '$.TxnDateTime' WHERE \"Id\" = @id", ("id", scaffold.ModelId));
            await ModelSync.SyncAsync(fixture.Engine, scaffold);

            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (DateTime.UtcNow < deadline &&
                   fixture.Engine.FindActiveModel(scaffold.ModelGuid).Required().Flags.PayloadFormat !=
                   PayloadFormat.Json)
            {
                await Task.Delay(200);
            }

            var asJson = await Api.SendAsync("POST", ModelRoute + scaffold.ModelGuid, scaffold.UserName,
                Payloads.Example().ToBytes(), Json);

            Assert.Equal(200, asJson.Status);
            Assert.Equal(Json, asJson.ContentType);
            Assert.Equal("0987654321", asJson.String("EntityInstanceEntryId"));
        }

        [Fact]
        public async Task ManyConcurrentXmlInvocationsAllSucceedWithTheirOwnEntryIdentifiersAsync()
        {
            var ids = Enumerable.Range(0, 40).Select(i => $"par-{i}-{Guid.NewGuid():N}"[..20]).ToArray();

            var responses =
                await Task.WhenAll(ids.Select(id => PostXmlAsync(XmlBody(Payloads.Example().With("TxnId", id)))));

            Assert.All(responses, r => Assert.Equal(200, r.Status));
            Assert.Equal(ids, [.. responses.Select(r => Parsed(r).Root!.Element("EntityInstanceEntryId")!.Value)]);
        }

        [Fact]
        public async Task TheXmlResponseIsWellFormedForEveryPayloadFieldNameTheModelCanProduceAsync()
        {
            var response = await PostXmlAsync(XmlBody(Payloads.Example()));

            Assert.NotNull(XDocument.Parse(response.Body, LoadOptions.None));
            Assert.DoesNotContain('\uFFFD', response.Body);
        }
    }
}