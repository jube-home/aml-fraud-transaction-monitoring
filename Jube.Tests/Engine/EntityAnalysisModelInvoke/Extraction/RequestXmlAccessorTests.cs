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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Interfaces;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Xunit;
using Xunit.Abstractions;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class RequestXmlAccessorTests(ITestOutputHelper output)
    {
        private const string Basic = """
                                     <Txn id="T-1"><TxnId>T-1</TxnId><Amount>12.5</Amount><Name>  Ada  </Name>
                                     <Empty/><Blank></Blank><Lines><Line n="1">a</Line><Line n="2">b</Line><Line n="3">c</Line></Lines>
                                     <When>2026-01-02T03:04:05Z</When><Flag>true</Flag></Txn>
                                     """;

        private static readonly string[] lineNames = ["a", "b", "c"];

        private static RequestXmlAccessor Parse(string xml)
        {
            return RequestXmlAccessor.Create(new MemoryStream(Encoding.UTF8.GetBytes(xml)));
        }

        private static RequestXmlAccessor Parse(byte[] bytes)
        {
            return RequestXmlAccessor.Create(new MemoryStream(bytes));
        }

        [Theory]
        [InlineData("/Txn/TxnId", "T-1")]
        [InlineData("/Txn/Amount", "12.5")]
        [InlineData("/Txn/Name", "  Ada  ")]
        [InlineData("/Txn/@id", "T-1")]
        [InlineData("//TxnId", "T-1")]
        [InlineData("/Txn/Lines/Line[2]", "b")]
        [InlineData("/Txn/Lines/Line[@n='3']", "c")]
        [InlineData("/Txn/Lines/Line[last()]", "c")]
        [InlineData("/Txn/Lines/Line[@n='2']/@n", "2")]
        [InlineData("/Txn/TxnId/text()", "T-1")]
        [InlineData("/Txn/Flag", "true")]
        [InlineData("/Txn/When", "2026-01-02T03:04:05Z")]
        public void AnExplicitXPathSelectsTheValueOfTheFirstMatchingNode(string path, string expected)
        {
            Parse(Basic).SelectToString(path).Should().Be(expected);
        }

        [Theory]
        [InlineData("/Txn/Missing")]
        [InlineData("/Txn/Lines/Line[9]")]
        [InlineData("/Other/TxnId")]
        [InlineData("/Txn/@nope")]
        [InlineData("//Nothing")]
        public void AnXPathThatMatchesNothingSelectsNull(string path)
        {
            Parse(Basic).SelectToString(path).Should().BeNull();
            Parse(Basic).TrySelectToString(path, out var value).Should().BeFalse();
            value.Should().BeNull();
        }

        [Theory]
        [InlineData("/Txn/Empty")]
        [InlineData("/Txn/Blank")]
        public void AnElementThatIsPresentButEmptySelectsAnEmptyStringAndNotNull(string path)
        {
            Parse(Basic).SelectToString(path).Should().Be(string.Empty);
        }

        [Theory]
        [InlineData("count(/Txn/Lines/Line)", "3")]
        [InlineData("count(/Txn/Missing)", "0")]
        [InlineData("string(/Txn/TxnId)", "T-1")]
        [InlineData("normalize-space(/Txn/Name)", "Ada")]
        [InlineData("concat(/Txn/TxnId,'-',/Txn/Amount)", "T-1-12.5")]
        [InlineData("boolean(/Txn/Flag)", "true")]
        [InlineData("boolean(/Txn/Missing)", "false")]
        [InlineData("/Txn/Amount * 2", "25")]
        [InlineData("sum(/Txn/Amount)", "12.5")]
        [InlineData("1 div 3", "0.3333333333333333")]
        public void ExpressionsThatDoNotReturnANodeAreEvaluatedAndRenderedInTheInvariantCulture(string path,
            string expected)
        {
            var previous = System.Globalization.CultureInfo.CurrentCulture;

            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                Parse(Basic).SelectToString(path).Should().Be(expected);
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void SelectReturnsTheDefaultWithTheFallbackFlagWhenNothingMatches()
        {
            var selection = Parse(Basic).Select("/Txn/Missing", "dflt");

            selection.Value.Should().Be("dflt");
            selection.DefaultFallback.Should().BeTrue();
            selection.Error.Should().BeNull();
        }

        [Fact]
        public void SelectDoesNotFallBackToTheDefaultWhenTheNodeIsPresentAndEmpty()
        {
            var selection = Parse(Basic).Select("/Txn/Empty", "dflt");

            selection.Value.Should().BeEmpty();
            selection.DefaultFallback.Should().BeFalse();
        }

        [Fact]
        public void SelectReturnsNullWithNoFallbackWhenNothingMatchesAndThereIsNoDefault()
        {
            var selection = Parse(Basic).Select("/Txn/Missing", null);

            selection.Value.Should().BeNull();
            selection.DefaultFallback.Should().BeFalse();
        }

        [Theory]
        [InlineData("/Txn/[")]
        [InlineData("///")]
        [InlineData("/Txn/Lines/Line[")]
        [InlineData("//*[@a=")]
        [InlineData("$.TxnId")]
        [InlineData("foo(")]
        public void AnInvalidXPathIsReportedAsAnErrorOnSelectAndNeverThrows(string path)
        {
            var accessor = Parse(Basic);

            var selection = accessor.Select(path, null);

            selection.Value.Should().BeNull();
            selection.Error.Should().NotBeNull();
        }

        [Fact]
        public void AnInvalidXPathWithADefaultFallsBackToTheDefaultAndKeepsTheError()
        {
            var selection = Parse(Basic).Select("/Txn/[", "dflt");

            selection.Value.Should().Be("dflt");
            selection.DefaultFallback.Should().BeTrue();
            selection.Error.Should().NotBeNull();
        }

        [Fact]
        public void AnUnregisteredNamespacePrefixIsAnInvalidPathAndAPathWithoutPrefixNowMatchesANamespacedElement()
        {
            const string namespaced = "<n:Txn xmlns:n=\"urn:x\"><n:TxnId>T-9</n:TxnId></n:Txn>";

            Parse(namespaced).Select("/n:Txn/n:TxnId", null).Error.Should().NotBeNull();
            Parse(namespaced).SelectToString("/Txn/TxnId").Should().Be("T-9");
        }

        [Theory]
        [InlineData("/*[local-name()='Txn']/*[local-name()='TxnId']")]
        [InlineData("//*[local-name()='TxnId']")]
        [InlineData("/*[local-name()='Txn']/*[local-name()='TxnId' and namespace-uri()='']")]
        public void ALocalNamePathSelectsANamespacedElementWithoutAnyPrefixBeingRegistered(string path)
        {
            const string namespaced = "<n:Txn xmlns:n=\"urn:x\"><n:TxnId>T-9</n:TxnId></n:Txn>";

            Parse(namespaced).SelectToString(path).Should().Be("T-9");
        }

        [Fact]
        public void ADefaultNamespaceIsMatchedByLocalNameAndByAnUnprefixedName()
        {
            const string defaulted = "<Txn xmlns=\"urn:d\"><TxnId>T-8</TxnId></Txn>";

            Parse(defaulted).SelectToString("/Txn/TxnId").Should().Be("T-8");
            Parse(defaulted).SelectToString("/*[local-name()='Txn']/*[local-name()='TxnId']").Should().Be("T-8");
        }

        private const string Pacs008 = """
                                       <?xml version="1.0" encoding="UTF-8"?>
                                       <Document xmlns="urn:iso:std:iso:20022:tech:xsd:pacs.008.001.08" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
                                         <FIToFICstmrCdtTrf>
                                           <GrpHdr><MsgId>MSG-0001</MsgId><CreDtTm>2026-01-02T03:04:05Z</CreDtTm><NbOfTxs>1</NbOfTxs></GrpHdr>
                                           <CdtTrfTxInf>
                                             <PmtId><InstrId>INSTR-1</InstrId><EndToEndId>E2E-1</EndToEndId></PmtId>
                                             <IntrBkSttlmAmt Ccy="EUR">1250.75</IntrBkSttlmAmt>
                                             <Dbtr><Nm>Ada Lovelace</Nm></Dbtr>
                                             <Cdtr><Nm>Grace Hopper</Nm></Cdtr>
                                           </CdtTrfTxInf>
                                         </FIToFICstmrCdtTrf>
                                       </Document>
                                       """;

        [Theory]
        [InlineData("/Document/FIToFICstmrCdtTrf/GrpHdr/MsgId", "MSG-0001")]
        [InlineData("/Document/FIToFICstmrCdtTrf/CdtTrfTxInf/IntrBkSttlmAmt", "1250.75")]
        [InlineData("/Document/FIToFICstmrCdtTrf/CdtTrfTxInf/IntrBkSttlmAmt/@Ccy", "EUR")]
        [InlineData("//Cdtr/Nm", "Grace Hopper")]
        [InlineData("//Dbtr/Nm", "Ada Lovelace")]
        [InlineData("count(//Nm)", "2")]
        [InlineData(
            "/*[local-name()='Document']/*[local-name()='FIToFICstmrCdtTrf']/*[local-name()='GrpHdr']/*[local-name()='MsgId']",
            "MSG-0001")]
        public void APlainPathSelectsFromAnIso20022MessageThatDeclaresADefaultNamespace(string path, string expected)
        {
            Parse(Pacs008).SelectToString(path).Should().Be(expected);
        }

        [Theory]
        [InlineData("/Envelope/Body/Txn/Id", "B-1")]
        [InlineData("/Envelope/Body/Txn/Amount", "9.5")]
        [InlineData("//Id", "B-1")]
        [InlineData("/Envelope/Body/Txn/Amount/@currency", "GBP")]
        [InlineData("/*[local-name()='Envelope']/*[local-name()='Body']/*[local-name()='Txn']/*[local-name()='Id']",
            "B-1")]
        public void MixedPrefixedNamespacesAreAddressedByLocalName(string path, string expected)
        {
            const string xml = "<e:Envelope xmlns:e=\"urn:env\" xmlns:t=\"urn:txn\" xmlns:c=\"urn:cur\"><e:Body>" +
                               "<t:Txn><t:Id>B-1</t:Id><t:Amount c:currency=\"GBP\">9.5</t:Amount></t:Txn></e:Body></e:Envelope>";

            Parse(xml).SelectToString(path).Should().Be(expected);
        }

        [Fact]
        public void AttributesInAnyNamespaceAreAddressedByLocalNameAndDeclarationsAreHidden()
        {
            const string xml =
                "<Txn xmlns=\"urn:d\" xmlns:x=\"urn:x\" x:kind=\"wire\" plain=\"p\"><V x:n=\"1\"/></Txn>";
            var accessor = Parse(xml);

            accessor.SelectToString("/Txn/@kind").Should().Be("wire");
            accessor.SelectToString("/Txn/@plain").Should().Be("p");
            accessor.SelectToString("/Txn/V/@n").Should().Be("1");
            accessor.SelectToString("count(/Txn/@*)").Should().Be("2", "the xmlns declarations are not attributes");
            accessor.SelectToString("/Txn/@xmlns").Should().BeNull();
            accessor.Select("/Txn/@x:kind", null).Error.Should().NotBeNull("a prefixed path was never supported");
        }

        [Fact]
        public void APrefixedPathIsStillAnErrorBecauseNoPrefixMapExists()
        {
            const string xml = "<d:Txn xmlns:d=\"urn:d\"><d:Id>1</d:Id></d:Txn>";

            Parse(xml).Select("/d:Txn/d:Id", null).Error.Should().NotBeNull();
        }

        [Fact]
        public void ADocumentWithNoNamespaceIsUnchanged()
        {
            var accessor = Parse(Basic);

            accessor.SelectToString("/Txn/TxnId").Should().Be("T-1");
            accessor.SelectToString("/Txn/@id").Should().Be("T-1");
            accessor.SelectToString("/Txn/Lines/Line[@n='3']").Should().Be("c");
            accessor.SelectToString("count(/Txn/Lines/Line)").Should().Be("3");
            accessor.Document.DocumentElement!.NamespaceURI.Should().BeEmpty();
        }

        [Fact]
        public void TheSameLocalNameInTwoNamespacesSelectsTheFirstInDocumentOrder()
        {
            const string xml =
                "<r xmlns:a=\"urn:a\" xmlns:b=\"urn:b\"><b:Id>second-ns-first-in-doc</b:Id><a:Id>first-ns-later</a:Id></r>";
            var accessor = Parse(xml);

            accessor.SelectToString("/r/Id").Should().Be("second-ns-first-in-doc");
            accessor.SelectToString("count(/r/Id)").Should().Be("2");
        }

        [Fact]
        public void NamespaceUriIsEmptyBecauseNamespacesAreNotKept()
        {
            const string xml = "<Txn xmlns=\"urn:d\"><Id>1</Id></Txn>";

            Parse(xml).SelectToString("namespace-uri(/Txn)").Should().BeEmpty();
        }

        [Fact]
        public void TheXmlNamespaceAttributesAreKeptAsTheyWere()
        {
            var accessor = Parse("<Txn xml:lang=\"en\" xmlns=\"urn:d\"/>");

            accessor.SelectToString("/Txn/@*[local-name()='lang']").Should().Be("en");
            accessor.SelectToString("count(/Txn/@*)").Should().Be("1");
        }

        [Fact]
        public void ADoctypeIsStillRefusedOnANamespacedMessage()
        {
            var act = () => Parse("<!DOCTYPE d [<!ENTITY a \"x\">]><Document xmlns=\"urn:iso\">&a;</Document>");

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void AnExternalEntityOnANamespacedMessageIsStillRefusedAndNothingIsRead()
        {
            var marker = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(marker, "SECRET-" + Guid.NewGuid().ToString("N"));

            try
            {
                var xml =
                    $"<?xml version=\"1.0\"?><!DOCTYPE Document [<!ENTITY xxe SYSTEM \"file://{marker}\">]><Document xmlns=\"urn:iso\"><Id>&xxe;</Id></Document>";

                var act = () => Parse(xml);

                act.Should().Throw<XmlException>();
            }
            finally
            {
                File.Delete(marker);
            }
        }

        [Fact]
        public void ABillionLaughsOnANamespacedMessageIsStillRefusedQuickly()
        {
            const string xml =
                "<?xml version=\"1.0\"?><!DOCTYPE lolz [<!ENTITY lol \"lol\"><!ENTITY lol2 \"&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;\">]><lolz xmlns=\"urn:x\">&lol2;</lolz>";
            var started = DateTime.UtcNow;

            var act = () => Parse(xml);

            act.Should().Throw<XmlException>();
            (DateTime.UtcNow - started).Should().BeLessThan(TimeSpan.FromSeconds(5));
        }

        [Fact]
        public void ANamespaceAwareMalformedDocumentStillThrowsAnXmlException()
        {
            var act = () => Parse("<a:Txn xmlns:a=\"urn:a\"><a:Id>1</a:Txn>");
            act.Should().Throw<XmlException>();

            var unbound = () => Parse("<a:Txn><a:Id>1</a:Id></a:Txn>");
            unbound.Should().Throw<XmlException>("an undeclared prefix is still a well-formedness error");
        }

        [Fact]
        public void ExtractingFromAPacs008MessageIsTimedAgainstTheOldLoaderAndTheRatioReported()
        {
            var bytes = Encoding.UTF8.GetBytes(Pacs008);
            const int iterations = 20_000;
            var paths = new[]
            {
                "/Document/FIToFICstmrCdtTrf/GrpHdr/MsgId", "/Document/FIToFICstmrCdtTrf/CdtTrfTxInf/IntrBkSttlmAmt",
                "/Document/FIToFICstmrCdtTrf/CdtTrfTxInf/IntrBkSttlmAmt/@Ccy", "//Dbtr/Nm", "//Cdtr/Nm"
            };
            var oldPaths = new[]
            {
                "/*[local-name()='Document']/*[local-name()='FIToFICstmrCdtTrf']/*[local-name()='GrpHdr']/*[local-name()='MsgId']",
                "/*[local-name()='Document']/*[local-name()='FIToFICstmrCdtTrf']/*[local-name()='CdtTrfTxInf']/*[local-name()='IntrBkSttlmAmt']",
                "/*[local-name()='Document']/*[local-name()='FIToFICstmrCdtTrf']/*[local-name()='CdtTrfTxInf']/*[local-name()='IntrBkSttlmAmt']/@Ccy",
                "//*[local-name()='Dbtr']/*[local-name()='Nm']", "//*[local-name()='Cdtr']/*[local-name()='Nm']"
            };

            Old();
            New();

            var oldBest = TimeSpan.MaxValue;
            var newBest = TimeSpan.MaxValue;

            for (var round = 0; round < 7; round++)
            {
                var o = Old();
                var n = New();
                oldBest = o < oldBest ? o : oldBest;
                newBest = n < newBest ? n : newBest;
            }

            output.WriteLine(
                $"pacs.008 load and 5 selects x {iterations}: old loader {oldBest.TotalMilliseconds:0} ms " +
                $"({oldBest.TotalMilliseconds * 1000 / iterations:0.0} us each), namespace agnostic {newBest.TotalMilliseconds:0} ms " +
                $"({newBest.TotalMilliseconds * 1000 / iterations:0.0} us each), ratio {newBest / oldBest:0.00}");

            newBest.Should().BeLessThan(TimeSpan.FromSeconds(60));

            return;

            TimeSpan Old()
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();

                for (var i = 0; i < iterations; i++)
                {
                    var settings = new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersFromEntities = 0,
                        IgnoreComments = true, IgnoreProcessingInstructions = true
                    };
                    using var reader = XmlReader.Create(new MemoryStream(bytes), settings);
                    var document = new XmlDocument { XmlResolver = null, PreserveWhitespace = false };
                    document.Load(reader);
                    var navigator = document.CreateNavigator()!;

                    foreach (var path in oldPaths)
                    {
                        _ = navigator.Evaluate(path);
                    }
                }

                return watch.Elapsed;
            }

            TimeSpan New()
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();

                for (var i = 0; i < iterations; i++)
                {
                    var accessor = RequestXmlAccessor.Create(new MemoryStream(bytes));

                    foreach (var path in paths)
                    {
                        _ = accessor.SelectToString(path);
                    }
                }

                return watch.Elapsed;
            }
        }

        [Fact]
        public void TheTypedFastPathMembersAlwaysDeclineSoTheCallerFallsBackToTheStringRoute()
        {
            var accessor = Parse(Basic);

            accessor.TryGetInt32("/Txn/TxnId", out var i).Should().BeFalse();
            i.Should().Be(0);
            accessor.TryGetDouble("/Txn/Amount", out var d).Should().BeFalse();
            d.Should().Be(0);
            accessor.TryGetBoolean("/Txn/Flag", out var b).Should().BeFalse();
            b.Should().BeFalse();
        }

        [Fact]
        public void AnEmptyStreamYieldsNullSelectionsAndNoDocument()
        {
            var accessor = Parse([]);

            accessor.Document.Should().BeNull();
            accessor.SelectToString("/Txn/TxnId").Should().BeNull();
            accessor.Select("/Txn/TxnId", "dflt").Value.Should().Be("dflt");
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void ABlankPathSelectsNull(string path)
        {
            Parse(Basic).SelectToString(path).Should().BeNull();
        }

        [Theory]
        [InlineData("<Txn><TxnId>x</TxnId>")]
        [InlineData("<Txn><TxnId>x</Txn></TxnId>")]
        [InlineData("not xml at all")]
        [InlineData("{\"TxnId\":\"x\"}")]
        [InlineData("<Txn></Txn><Txn></Txn>")]
        [InlineData("<Txn a=\"1\" a=\"2\"/>")]
        [InlineData("<Txn>&undefined;</Txn>")]
        [InlineData("<Txn>\u0001</Txn>")]
        [InlineData("<1Txn/>")]
        [InlineData("<Txn")]
        [InlineData("\0")]
        public void MalformedDocumentsThrowAnXmlExceptionFromCreate(string xml)
        {
            var act = () => Parse(xml);

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void ADoctypeIsRefusedSoNoEntityOrExternalSubsetIsEverProcessed()
        {
            var act = () => Parse("<!DOCTYPE Txn [<!ENTITY a \"x\">]><Txn>&a;</Txn>");

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void AnExternalEntityReadingALocalFileIsRefusedAndNothingIsRead()
        {
            var marker = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(marker, "SECRET-" + Guid.NewGuid().ToString("N"));

            try
            {
                var xml =
                    $"<?xml version=\"1.0\"?><!DOCTYPE Txn [<!ENTITY xxe SYSTEM \"file://{marker}\">]><Txn><TxnId>&xxe;</TxnId></Txn>";

                var act = () => Parse(xml);

                act.Should().Throw<XmlException>();
            }
            finally
            {
                File.Delete(marker);
            }
        }

        [Fact]
        public void AnExternalEntityReachingOutToTheNetworkIsRefusedBeforeAnyConnectionIsMade()
        {
            const string xml =
                "<?xml version=\"1.0\"?><!DOCTYPE Txn [<!ENTITY xxe SYSTEM \"http://127.0.0.1:9/never\">]><Txn>&xxe;</Txn>";

            var act = () => Parse(xml);

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void ABillionLaughsDocumentIsRefusedWithoutExpandingAnything()
        {
            const string xml = """
                               <?xml version="1.0"?>
                               <!DOCTYPE lolz [
                               <!ENTITY lol "lol">
                               <!ENTITY lol2 "&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;">
                               <!ENTITY lol3 "&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;">
                               <!ENTITY lol4 "&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;">
                               <!ENTITY lol5 "&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;">
                               <!ENTITY lol6 "&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;">
                               ]>
                               <lolz>&lol6;</lolz>
                               """;

            var started = DateTime.UtcNow;

            var act = () => Parse(xml);

            act.Should().Throw<XmlException>();
            (DateTime.UtcNow - started).Should().BeLessThan(TimeSpan.FromSeconds(5));
        }

        [Fact]
        public void TheFiveBuiltInEntitiesAndNumericCharacterReferencesAreDecoded()
        {
            var accessor =
                Parse("<Txn><V>a &amp; b &lt; c &gt; d &quot;e&quot; &apos;f&apos; &#65;&#x42; &#x20AC;</V></Txn>");

            accessor.SelectToString("/Txn/V").Should().Be("a & b < c > d \"e\" 'f' AB \u20AC");
        }

        [Fact]
        public void CdataIsReturnedAsTextAndCommentsAndProcessingInstructionsAreIgnored()
        {
            var accessor = Parse("<Txn><!-- note --><V>pre<![CDATA[ <raw> & ]]>post<?pi data?></V></Txn>");

            accessor.SelectToString("/Txn/V").Should().Be("pre <raw> & post");
        }

        [Fact]
        public void MixedContentIsConcatenatedInDocumentOrder()
        {
            Parse("<Txn><V>a<b>B</b>c<b>D</b>e</V></Txn>").SelectToString("/Txn/V").Should().Be("aBcDe");
        }

        [Fact]
        public void AUtf8ByteOrderMarkIsHonouredAndNotPartOfTheValue()
        {
            var bytes = new UTF8Encoding(true).GetPreamble()
                .Concat([.. "<Txn><V>x</V></Txn>"u8]).ToArray();

            Parse(bytes).SelectToString("/Txn/V").Should().Be("x");
        }

        [Fact]
        public void AUtf16DocumentWithAByteOrderMarkIsDecoded()
        {
            var bytes = Encoding.Unicode.GetPreamble()
                .Concat(Encoding.Unicode.GetBytes(
                    "<?xml version=\"1.0\" encoding=\"utf-16\"?><Txn><V>caf\u00E9</V></Txn>"))
                .ToArray();

            Parse(bytes).SelectToString("/Txn/V").Should().Be("caf\u00E9");
        }

        [Fact]
        public void ADeclaredLatinOneEncodingIsHonoured()
        {
            var latin1 = Encoding.Latin1;
            var bytes = latin1.GetBytes("<?xml version=\"1.0\" encoding=\"ISO-8859-1\"?><Txn><V>caf\u00E9</V></Txn>");

            Parse(bytes).SelectToString("/Txn/V").Should().Be("caf\u00E9");
        }

        [Fact]
        public void SurrogatePairsAndRightToLeftTextSurviveIntact()
        {
            Parse("<Txn><V>\uD83D\uDE00 \u05E9\u05DC\u05D5\u05DD</V></Txn>").SelectToString("/Txn/V")
                .Should().Be("\uD83D\uDE00 \u05E9\u05DC\u05D5\u05DD");
        }

        [Fact]
        public void ElementNamesAreCaseSensitive()
        {
            var accessor = Parse(Basic);

            accessor.SelectToString("/Txn/txnid").Should().BeNull();
            accessor.SelectToString("/txn/TxnId").Should().BeNull();
        }

        [Fact]
        public void TheFirstOfSeveralMatchingNodesIsReturnedInDocumentOrder()
        {
            Parse("<Txn><V>1</V><V>2</V><V>3</V></Txn>").SelectToString("//V").Should().Be("1");
        }

        [Fact]
        public void ADeeplyNestedDocumentIsParsedAndQueriedWithoutExhaustingTheStack()
        {
            const int depth = 2000;
            var xml = string.Concat(Enumerable.Range(0, depth).Select(_ => "<n>")) + "leaf" +
                      string.Concat(Enumerable.Range(0, depth).Select(_ => "</n>"));

            Parse(xml).SelectToString("string(/n)").Should().Be("leaf");
        }

        [Fact]
        public void AWideDocumentWithTenThousandSiblingsIsQueriedByPosition()
        {
            var xml = "<r>" + string.Concat(Enumerable.Range(0, 10_000).Select(i => $"<i>{i}</i>")) + "</r>";

            var accessor = Parse(xml);

            accessor.SelectToString("/r/i[9999]").Should().Be("9998");
            accessor.SelectToString("count(/r/i)").Should().Be("10000");
        }

        [Fact]
        public void TheSameExpressionUsedFromManyThreadsAtOnceAlwaysGivesTheSameAnswer()
        {
            var accessors = Enumerable.Range(0, 8).Select(i => Parse($"<Txn><V>{i}</V></Txn>")).ToArray();

            var failures = new System.Collections.Concurrent.ConcurrentBag<string>();

            Parallel.For(0, 4000, n =>
            {
                var which = n % accessors.Length;
                var value = accessors[which].SelectToString("/Txn/V");

                if (value != which.ToString())
                {
                    failures.Add($"{which}:{value}");
                }
            });

            failures.Should().BeEmpty();
        }

        [Fact]
        public void MoreDistinctExpressionsThanTheCacheHoldsAreStillEvaluatedCorrectly()
        {
            var accessor = Parse(Basic);

            for (var i = 0; i < 5000; i++)
            {
                accessor.SelectToString($"/Txn/Lines/Line[{i % 3 + 1}] | /Txn/Missing{i}").Should()
                    .Be(lineNames[i % 3]);
            }
        }

        [Fact]
        public void ReferenceDateFromTheBodyIsParsedAndReturnedInUtc()
        {
            var now = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Parse("<Txn><D>2026-01-02T03:04:05+01:00</D></Txn>").ReferenceDate(1, "/Txn/D", false, now)
                .Should().Be(new DateTime(2026, 1, 2, 2, 4, 5, DateTimeKind.Utc));
        }

        [Fact]
        public void ReferenceDateFromTheClockIgnoresTheBody()
        {
            var now = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Parse("<Txn><D>2026-01-02T03:04:05Z</D></Txn>").ReferenceDate(3, "/Txn/D", false, now).Should().Be(now);
        }

        [Theory]
        [InlineData("<Txn/>")]
        [InlineData("<Txn><D/></Txn>")]
        [InlineData("<Txn><D>not a date</D></Txn>")]
        public void ReferenceDateFallsBackToNowWhenMissingBlankOrUnparseable(string xml)
        {
            var now = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Parse(xml).ReferenceDate(1, "/Txn/D", false, now).Should().Be(now);
        }

        [Fact]
        public void ReferenceDateTreatsAnOffsetlessValueAsUniversalUnlessLocalIsAssumed()
        {
            var now = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var accessor = Parse("<Txn><D>2026-01-02T03:04:05</D></Txn>");

            accessor.ReferenceDate(1, "/Txn/D", false, now).Should()
                .Be(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
            accessor.ReferenceDate(1, "/Txn/D", true, now).Should()
                .Be(DateTime.SpecifyKind(
                    new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified)
                    - Data.Context.UtcTimestampStorage.HostTimeZone.GetUtcOffset(new DateTime(2026, 1, 2, 3, 4, 5)),
                    DateTimeKind.Utc));
        }

        [Fact]
        public void ReferenceDateWithAnEmptyStreamIsNow()
        {
            var now = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Parse([]).ReferenceDate(1, "/Txn/D", false, now).Should().Be(now);
        }

        [Fact]
        public void AttachingTheDocumentDefersTheXmlDocumentAndLeavesTheJObjectNull()
        {
            var accessor = Parse(Basic);
            var payload = new EntityAnalysisModelInstanceEntryPayload { JObject = new Newtonsoft.Json.Linq.JObject() };

            accessor.AttachDocument(payload);

            payload.JObject.Should().BeNull();
            payload.XmlDocument.Should().BeSameAs(accessor.Document);
            (payload.XmlDocument?.DocumentElement?.Name).Should().Be("Txn");
        }

        [Fact]
        public void TheAttachedXmlDocumentIsTheOneTheExtractionReadSoScriptsSeeTheSameInput()
        {
            var accessor = Parse(Basic);
            var payload = new EntityAnalysisModelInstanceEntryPayload();

            accessor.AttachDocument(payload);

            payload.XmlDocument.SelectSingleNode("/Txn/TxnId")!.InnerText.Should()
                .Be(accessor.SelectToString("/Txn/TxnId"));
        }

        [Fact]
        public void ClearingTheXmlDocumentLeavesTheAccessorUsableAndTheDocumentCollectable()
        {
            var accessor = Parse(Basic);
            var payload = new EntityAnalysisModelInstanceEntryPayload();
            accessor.AttachDocument(payload);

            payload.XmlDocument = null;

            payload.XmlDocument.Should().BeNull();
            accessor.SelectToString("/Txn/TxnId").Should().Be("T-1");
        }

        [Fact]
        public void AnEmptyStreamAttachesANullDocument()
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload();

            Parse([]).AttachDocument(payload);

            payload.XmlDocument.Should().BeNull();
        }

        [Fact]
        public void TheParsedDocumentCarriesNoDocumentTypeSoThereIsNothingForALaterScriptToResolve()
        {
            Parse(Basic).Document.DocumentType.Should().BeNull();
        }

        [Fact]
        public void TheAccessorImplementsTheSharedInterfaceSoTheExtractorCanUseEitherFormat()
        {
            IRequestFieldAccessor accessor = Parse(Basic);

            accessor.SelectToString("/Txn/TxnId").Should().Be("T-1");
        }

        [Theory]
        [InlineData("1.0;")]
        [InlineData("1.00W45pz4p")]
        [InlineData("1.0;cat /etc/passwd;")]
        public void AMalformedVersionInTheDeclarationIsRefusedAsMalformedXml(string version)
        {
            var body = $"<?xml version=\"{version}\" encoding=\"utf-8\"?><Txn><TxnId>T-1</TxnId></Txn>";

            var parse = () => Parse(body);

            parse.Should().Throw<XmlException>();
        }

        [Fact]
        public void ARepeatedParseOfTheSameBytesGivesIndependentDocuments()
        {
            var bytes = Encoding.UTF8.GetBytes(Basic);

            var first = Parse(bytes);
            var second = Parse(bytes);

            first.Document.Should().NotBeSameAs(second.Document);
            first.Document.DocumentElement!.RemoveAll();
            second.SelectToString("/Txn/TxnId").Should().Be("T-1");
        }
    }
}