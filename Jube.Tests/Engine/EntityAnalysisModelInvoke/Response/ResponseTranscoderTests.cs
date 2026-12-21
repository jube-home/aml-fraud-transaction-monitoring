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

using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Response
{
    [Trait("Category", "Unit")]
    public sealed class ResponseTranscoderTests
    {
        private static XDocument Xml(string json)
        {
            return XDocument.Parse(Encoding.UTF8.GetString(ResponseTranscoder.JsonToXml(Encoding.UTF8.GetBytes(json))));
        }

        private static string Compact(string json)
        {
            return Xml(json).Root!.ToString(SaveOptions.DisableFormatting);
        }

        [Fact]
        public void AnObjectBecomesChildElementsUnderTheResponseRootInPropertyOrder()
        {
            Compact("{\"B\":\"2\",\"A\":\"1\",\"C\":\"3\"}").Should()
                .Be("<Response><B>2</B><A>1</A><C>3</C></Response>");
        }

        [Fact]
        public void NestedObjectsNestAsElements()
        {
            Compact("{\"Payload\":{\"Amount\":10,\"Who\":{\"Name\":\"Ada\"}}}").Should()
                .Be("<Response><Payload><Amount>10</Amount><Who><Name>Ada</Name></Who></Payload></Response>");
        }

        [Fact]
        public void AnArrayPropertyBecomesRepeatedSiblingElementsOfTheSameName()
        {
            Compact("{\"Tag\":[\"a\",\"b\",\"c\"]}").Should()
                .Be("<Response><Tag>a</Tag><Tag>b</Tag><Tag>c</Tag></Response>");
        }

        [Fact]
        public void AnArrayOfObjectsBecomesRepeatedObjectElements()
        {
            Compact("{\"Line\":[{\"N\":1},{\"N\":2}]}").Should()
                .Be("<Response><Line><N>1</N></Line><Line><N>2</N></Line></Response>");
        }

        [Fact]
        public void ASingleElementArrayIsIndistinguishableFromTheScalarByDesign()
        {
            Compact("{\"Tag\":[\"a\"]}").Should().Be(Compact("{\"Tag\":\"a\"}"));
        }

        [Fact]
        public void AnEmptyArrayWritesNoElementAtAll()
        {
            Compact("{\"Tag\":[],\"X\":\"1\"}").Should().Be("<Response><X>1</X></Response>");
        }

        [Fact]
        public void ANullArrayItemIsAnEmptyElementSoPositionIsKept()
        {
            Compact("{\"Tag\":[\"a\",null,\"c\"]}").Should().Be("<Response><Tag>a</Tag><Tag /><Tag>c</Tag></Response>");
        }

        [Fact]
        public void ANestedArrayInsideAnArrayWritesItsItemsAsRepeatedElementsOfTheOuterName()
        {
            Compact("{\"M\":[[1,2],[3]]}").Should().Be("<Response><M>1</M><M>2</M><M>3</M></Response>");
        }

        [Fact]
        public void ANullPropertyIsOmittedAndSoReadsBackAsMissing()
        {
            Compact("{\"A\":null,\"B\":\"1\"}").Should().Be("<Response><B>1</B></Response>");
        }

        [Fact]
        public void AnEmptyStringIsAPresentEmptyElementWhichIsDifferentFromOmitted()
        {
            Compact("{\"A\":\"\"}").Should().Be("<Response><A></A></Response>");
        }

        [Fact]
        public void AnEmptyObjectIsAnEmptyElement()
        {
            Compact("{\"A\":{}}").Should().Be("<Response><A /></Response>");
        }

        [Fact]
        public void AnEmptyRootObjectIsAnEmptyResponse()
        {
            Compact("{}").Should().Be("<Response />");
        }

        [Fact]
        public void ARootArrayWrapsItsItemsInItemElements()
        {
            Compact("[1,2]").Should().Be("<Response><Item>1</Item><Item>2</Item></Response>");
        }

        [Theory]
        [InlineData("\"Empty POST body.\"", "Empty POST body.")]
        [InlineData("\"Reference Date can't be in the future.\"", "Reference Date can't be in the future.")]
        [InlineData("42", "42")]
        [InlineData("true", "true")]
        [InlineData("false", "false")]
        [InlineData("1.50", "1.50")]
        public void ARootScalarIsTheTextOfTheResponseElementSoTheErrorShapeMirrorsTheJson(string json, string text)
        {
            Xml(json).Root!.Name.LocalName.Should().Be("Response");
            Xml(json).Root!.Value.Should().Be(text);
        }

        [Fact]
        public void ARootNullIsAnEmptyResponse()
        {
            Compact("null").Should().Be("<Response />");
        }

        [Theory]
        [InlineData("1.10", "1.10")]
        [InlineData("0.1", "0.1")]
        [InlineData("-0.0", "0.0")]
        [InlineData("12345678901234567890", "12345678901234567890")]
        [InlineData("1E+3", "1000")]
        [InlineData("3.14159265358979", "3.14159265358979")]
        [InlineData("0", "0")]
        [InlineData("-7", "-7")]
        [InlineData("1E+30", "1E+30")]
        public void NumbersKeepTheirPrecisionAndAreWrittenInTheInvariantCulture(string literal, string expected)
        {
            var previous = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
                Xml("{\"N\":" + literal + "}").Root!.Element("N")!.Value.Should().Be(expected);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void BooleansAreLowerCase()
        {
            Compact("{\"T\":true,\"F\":false}").Should().Be("<Response><T>true</T><F>false</F></Response>");
        }

        [Fact]
        public void DateLikeStringsAreCopiedVerbatimAndNeverReformatted()
        {
            Xml("{\"D\":\"2026-01-02T03:04:05.1234567+01:00\"}").Root!.Element("D")!.Value.Should()
                .Be("2026-01-02T03:04:05.1234567+01:00");
        }

        [Fact]
        public void TextIsEscapedSoTheResultIsWellFormed()
        {
            var xml = Xml("{\"S\":\"a & b < c > d \\\" e ' f\"}");

            xml.Root!.Element("S")!.Value.Should().Be("a & b < c > d \" e ' f");
        }

        [Fact]
        public void InvalidXmlControlCharactersAreReplacedSoTheOutputIsStillParseable()
        {
            var xml = Xml("{\"S\":\"a\\u0001b\\u0008c\\u000bd\\ufffee\"}");

            xml.Root!.Element("S")!.Value.Should().Be("a\uFFFDb\uFFFDc\uFFFDd\uFFFDe");
        }

        [Fact]
        public void TabNewlineAndCarriageReturnAreKeptBecauseTheyAreLegalInXml()
        {
            Xml("{\"S\":\"a\\tb\\nc\"}").Root!.Element("S")!.Value.Should().Be("a\tb\nc");
        }

        [Fact]
        public void SurrogatePairsAreKeptAndALoneSurrogateIsReplaced()
        {
            var good = ResponseTranscoder.Text("x\uD83D\uDE00y");
            var lone = ResponseTranscoder.Text("x\uD83Dy");

            good.Should().Be("x\uD83D\uDE00y");
            lone.Should().Be("x\uFFFDy");
        }

        [Fact]
        public void TextWithNothingToReplaceIsReturnedAsTheSameInstance()
        {
            const string value = "plain";

            ResponseTranscoder.Text(value).Should().BeSameAs(value);
        }

        [Theory]
        [InlineData(null, "_")]
        [InlineData("", "_")]
        [InlineData("Plain", "Plain")]
        [InlineData("with space", "with_x0020_space")]
        [InlineData("1starts", "_x0031_starts")]
        [InlineData("a:b", "a_x003A_b")]
        [InlineData("a<b", "a_x003C_b")]
        [InlineData("a&b", "a_x0026_b")]
        [InlineData("$ref", "_x0024_ref")]
        [InlineData("-dash", "_x002D_dash")]
        [InlineData("a.b-c_d", "a.b-c_d")]
        public void PropertyNamesAreEncodedIntoLegalElementNames(string name, string expected)
        {
            ResponseTranscoder.ElementName(name).Should().Be(expected);
        }

        [Fact]
        public void AnEncodedElementNameCanBeDecodedBackToTheOriginalProperty()
        {
            const string json = "{\"a b\":\"1\",\"1x\":\"2\",\"c:d\":\"3\",\"\":\"4\"}";

            var names = Xml(json).Root!.Elements().Select(e => System.Xml.XmlConvert.DecodeName(e.Name.LocalName))
                .ToArray();

            names.Should().Equal("a b", "1x", "c:d", "_");
        }

        [Fact]
        public void HostilePropertyNamesStillProduceAWellFormedDocument()
        {
            var json = new JObject
            {
                ["<script>"] = "x",
                ["a\"b"] = "y",
                ["]]>"] = "z",
                ["\u0001"] = "w",
                ["\uD83D\uDE00"] = "emoji"
            }.ToString();

            var act = () => Xml(json);

            act.Should().NotThrow();
        }

        [Fact]
        public void TheDocumentCarriesAnXmlDeclarationAndNoByteOrderMark()
        {
            var bytes = ResponseTranscoder.JsonToXml([.. "{\"A\":\"1\"}"u8]);
            var text = Encoding.UTF8.GetString(bytes);

            bytes.Take(3).Should().NotEqual([0xEF, 0xBB, 0xBF]);
            text.Should().StartWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        }

        [Fact]
        public void TheOutputIsUtf8AndRoundTripsNonAsciiText()
        {
            Xml("{\"S\":\"caf\u00E9 \u20AC \u05E9\"}").Root!.Element("S")!.Value.Should().Be("caf\u00E9 \u20AC \u05E9");
        }

        [Fact]
        public void NullOrEmptyInputIsReturnedUnchangedSoAnEmptyResponseStaysEmpty()
        {
            ResponseTranscoder.JsonToXml(null).Should().BeNull();
            ResponseTranscoder.JsonToXml([]).Should().BeEmpty();
        }

        [Fact]
        public void MalformedJsonInputThrowsAJsonExceptionAndIsNeverSwallowed()
        {
            var act = () => ResponseTranscoder.JsonToXml([.. "{\"A\":"u8]);

            act.Should().Throw<Newtonsoft.Json.JsonException>();
        }

        [Fact]
        public void ValueToXmlWritesAPlainStringAsTheTextOfTheResponseElement()
        {
            Encoding.UTF8.GetString(ResponseTranscoder.ValueToXml("Empty POST body.")).Should()
                .EndWith("<Response>Empty POST body.</Response>");
        }

        [Fact]
        public void ValueToXmlOfNullIsAnEmptyResponse()
        {
            Encoding.UTF8.GetString(ResponseTranscoder.ValueToXml(null)).Should().EndWith("<Response />");
        }

        [Fact]
        public void ValueToXmlOfAnObjectMatchesTranscodingItsJson()
        {
            var value = new { Message = "x", Count = 2 };
            var viaJson =
                ResponseTranscoder.JsonToXml(
                    Encoding.UTF8.GetBytes(Newtonsoft.Json.JsonConvert.SerializeObject(value)));

            ResponseTranscoder.ValueToXml(value).Should().Equal(viaJson);
        }

        [Fact]
        public void AFullPlatformShapedResponseTranscodesAndKeepsEveryValue()
        {
            const string json = """
                                {"EntityAnalysisModelInstanceEntryGuid":"7f9c1f06-0000-4000-8000-000000000001",
                                 "EntityAnalysisModelId":1,"ReferenceDate":"2026-11-22T10:00:00Z",
                                 "Payload":{"AccountId":"A1","Amount":125.50,"Flag":true,"Missing":null},
                                 "Activation":{"Rule A":{"Visible":true,"ResponseElevation":5.5}},
                                 "Abstraction":{"Sum":[1,2,3]},
                                 "Tag":["x","y"]}
                                """;

            var xml = Xml(json).Root!;

            xml.Element("EntityAnalysisModelId")!.Value.Should().Be("1");
            xml.Element("Payload")!.Element("Amount")!.Value.Should().Be("125.50");
            xml.Element("Payload")!.Element("Missing").Should().BeNull();
            xml.Element("Activation")!.Element("Rule_x0020_A")!.Element("ResponseElevation")!.Value.Should().Be("5.5");
            xml.Element("Abstraction")!.Elements("Sum").Select(e => e.Value).Should().Equal("1", "2", "3");
            xml.Elements("Tag").Select(e => e.Value).Should().Equal("x", "y");
        }

        [Fact]
        public void ALargeResponseOfFiftyThousandElementsTranscodesToWellFormedXml()
        {
            var json = new JObject
                    { ["Items"] = new JArray(Enumerable.Range(0, 50_000).Select(i => new JObject { ["I"] = i })) }
                .ToString();

            Xml(json).Root!.Elements("Items").Count().Should().Be(50_000);
        }

        [Fact]
        public void AResponseNestedWithinTheReaderDepthLimitTranscodes()
        {
            var json = string.Concat(Enumerable.Range(0, 60).Select(_ => "{\"n\":")) + "1" + new string('}', 60);

            Xml(json).Descendants("n").Count().Should().Be(60);
        }

        [Fact]
        public void AResponseNestedBeyondTheReaderDepthLimitIsRefusedInsteadOfOverflowingTheStack()
        {
            var json = string.Concat(Enumerable.Range(0, 200).Select(_ => "{\"n\":")) + "1" + new string('}', 200);

            var act = () => Xml(json);

            act.Should().Throw<Newtonsoft.Json.JsonReaderException>();
        }

        [Fact]
        public void TheContentTypeConstantsAreTheStandardMediaTypes()
        {
            ResponseTranscoder.JsonContentType.Should().Be("application/json");
            ResponseTranscoder.XmlContentType.Should().Be("application/xml");
        }
    }
}