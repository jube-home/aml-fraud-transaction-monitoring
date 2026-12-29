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
using System.Linq;
using System.Text;
using System.Xml.Linq;
using System.Xml.XPath;
using FluentAssertions;
using Jube.Service.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Service.Query.EntityAnalysisModelInvokeExample
{
    [Trait("Category", "Unit")]
    public sealed class InvokeExampleBuilderTests
    {
        private static readonly DateTime now = new(2026, 3, 10, 12, 30, 15, DateTimeKind.Utc);
        private static readonly Guid entry = Guid.Parse("11111111-2222-3333-4444-555555555555");

        private static InvokeExampleBody Build(bool xml, params InvokeExampleField[] fields)
        {
            return InvokeExampleBuilder.Build(xml, fields, xml ? "/Transaction/TxnId" : "$.TxnId",
                xml ? "/Transaction/TxnDateTime" : "$.TxnDateTime", now, entry, 4000);
        }

        private static JObject Json(InvokeExampleBody body)
        {
            using var reader = new JsonTextReader(new System.IO.StringReader(body.Body));
            reader.DateParseHandling = DateParseHandling.None;

            return JObject.Load(reader);
        }

        [Fact]
        public void TheEntryIdAndReferenceDateArePlacedAtTheirPaths()
        {
            var json = Json(Build(false));

            json["TxnId"]!.Value<string>().Should().Be(entry.ToString());
            json["TxnDateTime"]!.Value<string>().Should().Be("2026-03-10T12:30:15Z");
        }

        [Theory]
        [InlineData(1, null, "\"Example\"")]
        [InlineData(1, "GB", "\"GB\"")]
        [InlineData(2, null, "1")]
        [InlineData(2, "42", "42")]
        [InlineData(2, "notANumber", "1")]
        [InlineData(3, null, "100.5")]
        [InlineData(3, "9.25", "9.25")]
        [InlineData(4, null, "\"2026-03-10T12:30:15Z\"")]
        [InlineData(4, "30", "\"2026-02-08T12:30:15Z\"")]
        [InlineData(5, null, "true")]
        [InlineData(5, "False", "false")]
        [InlineData(5, "1", "true")]
        [InlineData(6, null, "51.5074")]
        [InlineData(7, null, "-0.1278")]
        [InlineData(8, null, "\"203.0.113.1\"")]
        public void TheDefaultValueIsUsedWhereSetAndASensibleValueOtherwise(int dataTypeId, string? defaultValue,
            string expected)
        {
            var json = Json(Build(false, new InvokeExampleField("f", "$.f", dataTypeId, defaultValue)));

            json["f"]!.ToString(Formatting.None).Should().Be(expected);
        }

        [Fact]
        public void NestedQuotedAndIndexedJsonPathsAreBuiltBackIntoADocument()
        {
            var body = Build(false,
                new InvokeExampleField("a", "$.Account.Holder.Name", 1, "Ann"),
                new InvokeExampleField("b", "Account.Id", 2, "7"),
                new InvokeExampleField("c", "$['Account']['Card Number']", 1, "4111"),
                new InvokeExampleField("d", "$.Items[1].Sku", 1, "S2"));
            var json = Json(body);

            body.CouldNotPlace.Should().BeEmpty();
            json.SelectToken("$.Account.Holder.Name")!.Value<string>().Should().Be("Ann");
            json.SelectToken("$.Account.Id")!.Value<int>().Should().Be(7);
            json.SelectToken("$['Account']['Card Number']")!.Value<string>().Should().Be("4111");
            json.SelectToken("$.Items[1].Sku")!.Value<string>().Should().Be("S2");
        }

        [Theory]
        [InlineData("$..Amount")]
        [InlineData("$.Items[*].Sku")]
        [InlineData("$.Items[?(@.a)]")]
        [InlineData("$.Items[1:2]")]
        [InlineData("$.Items[999]")]
        [InlineData("$")]
        [InlineData("")]
        [InlineData("[0].a")]
        public void AJsonPathThatCannotBeTurnedBackIsListedAsCouldNotPlace(string path)
        {
            var body = Build(false, new InvokeExampleField("awkward", path, 1, null));

            body.CouldNotPlace.Should().Equal("awkward");
        }

        [Fact]
        public void APathThroughAValueIsCouldNotPlaceAndTheSamePathTwiceIsNot()
        {
            var body = Build(false,
                new InvokeExampleField("first", "$.a", 1, "x"),
                new InvokeExampleField("again", "$.a", 1, "y"),
                new InvokeExampleField("through", "$.a.b", 1, "z"));

            body.CouldNotPlace.Should().Equal("through");
            Json(body)["a"]!.Value<string>().Should().Be("x");
        }

        [Fact]
        public void TheXmlExampleResolvesEveryPathTheWayTheEngineReadsIt()
        {
            var fields = new[]
            {
                new InvokeExampleField("a", "/Transaction/Account/Id", 2, "7"),
                new InvokeExampleField("b", "/Transaction/Account/@type", 1, "card<&>"),
                new InvokeExampleField("c", "Transaction/Item[2]/Sku", 1, "S2"),
                new InvokeExampleField("d", "/Transaction/Flag", 5, null)
            };

            var body = Build(true, fields);
            var document = XDocument.Parse(body.Body);

            body.CouldNotPlace.Should().BeEmpty();
            document.XPathEvaluate("string(/Transaction/TxnId)").Should().Be(entry.ToString());
            document.XPathEvaluate("string(/Transaction/TxnDateTime)").Should().Be("2026-03-10T12:30:15Z");
            document.XPathEvaluate("string(/Transaction/Account/Id)").Should().Be("7");
            document.XPathEvaluate("string(/Transaction/Account/@type)").Should().Be("card<&>");
            document.XPathEvaluate("string(/Transaction/Item[2]/Sku)").Should().Be("S2");
            document.XPathEvaluate("string(/Transaction/Flag)").Should().Be("true");
        }

        [Fact]
        public void AnAttributeListedAfterItsElementsValueIsStillPlaced()
        {
            var body = Build(true,
                new InvokeExampleField("a", "/Transaction/Amount", 2, "7"),
                new InvokeExampleField("b", "/Transaction/Amount/@currency", 1, "GBP"));
            var document = XDocument.Parse(body.Body);

            body.CouldNotPlace.Should().BeEmpty();
            document.XPathEvaluate("string(/Transaction/Amount)").Should().Be("7");
            document.XPathEvaluate("string(/Transaction/Amount/@currency)").Should().Be("GBP");
        }

        [Theory]
        [InlineData("//Amount")]
        [InlineData("/Other/Amount")]
        [InlineData("count(/Transaction/Item)")]
        [InlineData("/Transaction/ns:Amount")]
        [InlineData("/Transaction/Item[last()]")]
        [InlineData("/Transaction/TxnId/Deeper")]
        public void AnXPathThatCannotBeTurnedBackIsListedAsCouldNotPlace(string path)
        {
            var body = Build(true, new InvokeExampleField("awkward", path, 1, null));

            body.CouldNotPlace.Should().Equal("awkward");
        }

        [Fact]
        public void AnExampleLargerThanTheLimitIsWrittenCompactly()
        {
            var fields = Enumerable.Range(0, 20)
                .Select(i => new InvokeExampleField($"f{i}", $"$.f{i}", 1, "v"))
                .ToArray();

            var pretty = InvokeExampleBuilder.Build(false, fields, null, null, now, entry, 4000);
            var compact = InvokeExampleBuilder.Build(false, fields, null, null, now, entry, 10);

            pretty.Body.Should().Contain("\n");
            compact.Body.Should().NotContain("\n");
            Encoding.UTF8.GetByteCount(compact.Body).Should().BeLessThan(Encoding.UTF8.GetByteCount(pretty.Body));
        }

        [Fact]
        public void AModelWithNoPathsStillGivesADocument()
        {
            InvokeExampleBuilder.Build(false, [], null, null, now, entry, 4000).Body.Should().Be("{}");
            InvokeExampleBuilder.Build(true, [], null, null, now, entry, 4000).Body.Should().Be("<Request />");
        }
    }
}