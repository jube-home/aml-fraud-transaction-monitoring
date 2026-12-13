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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class EntityAnalysisModelXmlExtractorParityTests
    {
        private static readonly string[] texts =
        [
            "42", "-7", "0", "-0", "1", "1.0", "1.5", "1e3", "0.1", "3000000000", "-3000000000", "2147483647",
            "2147483648", "-2147483649", "12345678901234567890", "123.45", "true", "false", "True", "TRUE", "1", "yes",
            "abc", "", " 42 ", "1,5", "NaN", "Infinity", "-Infinity", "2026-11-07T10:11:12Z",
            "2026-01-02T03:04:05+01:00",
            "07/11/2026", "caf\u00E9 \u20AC", "a & b < c > d", "\uD83D\uDE00", "x\ty"
        ];

        private static readonly (string Name, int Type, string? DefaultValue)[] fields =
        [
            ("I", 2, null), ("I2", 2, "5"), ("D", 3, null), ("L", 6, null), ("G", 7, "2.5"), ("B", 5, null),
            ("B2", 5, "true"), ("S", 1, null), ("S2", 1, "dflt"), ("T", 4, null), ("T2", 4, "3"), ("P", 8, null),
            ("U", 99, null)
        ];

        private static EntityAnalysisModel NewModel(PayloadFormat format)
        {
            var xml = format == PayloadFormat.Xml;

            var model = new EntityAnalysisModel
            {
                Flags = { PayloadFormat = format },
                References =
                {
                    EntryXPath = xml ? "/Txn/TxnId" : "$.TxnId",
                    EntryName = "TxnId",
                    ReferenceDateXpath = xml ? "/Txn/TxnDateTime" : "$.TxnDateTime",
                    ReferenceDateName = "TxnDateTime",
                    ReferenceDatePayloadLocationTypeId = 1
                }
            };

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot)
            {
                EntityAnalysisModelRequestXPaths =
                [
                    .. fields.Select(f => new EntityAnalysisModelRequestXPath
                    {
                        Name = f.Name,
                        XPath = (xml ? "/Txn/" : "$.") + f.Name,
                        DataTypeId = f.Type,
                        ReportTable = true,
                        DefaultValue = f.DefaultValue
                    })
                ]
            }.Build());

            return model;
        }

        private static string JsonOf(IReadOnlyDictionary<string, string> values, string date)
        {
            List<string> members =
            [
                "\"TxnId\":\"T-1\"",
                "\"TxnDateTime\":" + JsonConvert.ToString(date),
                .. values.Select(v => JsonConvert.ToString(v.Key) + ":" + JsonConvert.ToString(v.Value))
            ];

            return "{" + string.Join(",", members) + "}";
        }

        private static string XmlOf(IReadOnlyDictionary<string, string> values, string date)
        {
            var builder = new StringBuilder("<Txn><TxnId>T-1</TxnId><TxnDateTime>" + SecurityElement.Escape(date) +
                                            "</TxnDateTime>");

            foreach (var value in values)
            {
                builder.Append("<").Append(value.Key).Append(">").Append(SecurityElement.Escape(value.Value))
                    .Append("</").Append(value.Key).Append(">");
            }

            return builder.Append("</Txn>").ToString();
        }

        private static string Extract(EntityAnalysisModel model, string body)
        {
            var extractor = new EntityAnalysisModelJsonExtractor(model, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp);

            var context = extractor.CreateContext(new MemoryStream(Encoding.UTF8.GetBytes(body)));
            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            var entries = new List<string>();

            // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
            foreach (var kv in payload.Payload)
            {
                var rendered = kv.Value.Type switch
                {
                    InternalValue.ValueType.String => "S:" + kv.Value.AsString(),
                    InternalValue.ValueType.DateTime => "T:" + kv.Value.AsDateTime()
                        .ToString("O", CultureInfo.InvariantCulture),
                    InternalValue.ValueType.Bool => "B:" + kv.Value.AsBool(),
                    InternalValue.ValueType.Double => "D:" + BitConverter.DoubleToInt64Bits(kv.Value.AsDouble()),
                    InternalValue.ValueType.Int => "I:" + kv.Value.AsInt(),
                    InternalValue.ValueType.Guid => "G:" + kv.Value.AsGuid(),
                    _ => "N"
                };

                entries.Add(kv.Key + "=" + rendered);
            }

            entries.Sort(StringComparer.Ordinal);

            var keys = payload.ArchiveKeys.Select(JsonConvert.SerializeObject).OrderBy(k => k, StringComparer.Ordinal);

            return Normalise(string.Join("|", entries) + "##" + string.Join("|", keys) + "##" +
                             payload.EntityInstanceEntryId + "##" +
                             payload.ReferenceDate.ToString("O", CultureInfo.InvariantCulture));
        }

        private static string Normalise(string text)
        {
            var now = DateTime.UtcNow;

            text = Regex.Replace(text, "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}",
                "GUID");

            return Regex.Replace(text, @"\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(\.\d+)?Z", match =>
            {
                var value = DateTime.Parse(match.Value, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

                for (var days = 0; days <= 30; days++)
                {
                    if (Math.Abs((value - now.AddDays(-days)).TotalSeconds) < 120)
                    {
                        return "NOW-" + days;
                    }
                }

                return match.Value;
            });
        }

        private static IReadOnlyDictionary<string, string> AllFieldsAs(string text)
        {
            return fields.ToDictionary(f => f.Name, _ => text);
        }

        [Fact]
        public void EveryTextInEveryFieldTypeGivesTheSamePayloadArchiveKeysEntryAndReferenceDateAsTheJsonFormat()
        {
            var json = NewModel(PayloadFormat.Json);
            var xml = NewModel(PayloadFormat.Xml);

            foreach (var text in texts)
            {
                var values = AllFieldsAs(text);

                Extract(xml, XmlOf(values, "2026-11-07T10:11:12Z")).Should()
                    .Be(Extract(json, JsonOf(values, "2026-11-07T10:11:12Z")), "text '{0}'", text);
            }
        }

        [Fact]
        public void EveryFieldTakingADifferentTextAtTheSameTimeStillMatchesTheJsonFormat()
        {
            var json = NewModel(PayloadFormat.Json);
            var xml = NewModel(PayloadFormat.Xml);
            var random = new Random(20261122);

            for (var i = 0; i < 400; i++)
            {
                var values = fields.ToDictionary(f => f.Name, _ => texts[random.Next(texts.Length)]);

                Extract(xml, XmlOf(values, "2026-11-07T10:11:12Z")).Should()
                    .Be(Extract(json, JsonOf(values, "2026-11-07T10:11:12Z")), string.Join(",", values));
            }
        }

        [Fact]
        public void AbsentFieldsTakeTheirDefaultsExactlyAsInTheJsonFormat()
        {
            var json = NewModel(PayloadFormat.Json);
            var xml = NewModel(PayloadFormat.Xml);
            var random = new Random(77);

            for (var i = 0; i < 300; i++)
            {
                var values = fields.Where(_ => random.Next(3) != 0)
                    .ToDictionary(f => f.Name, _ => texts[random.Next(texts.Length)]);

                Extract(xml, XmlOf(values, "2026-01-02T03:04:05+01:00")).Should()
                    .Be(Extract(json, JsonOf(values, "2026-01-02T03:04:05+01:00")), string.Join(",", values.Keys));
            }
        }

        [Fact]
        public void ANumberWrittenWithoutQuotesInJsonMatchesTheSameTextInXml()
        {
            var json = NewModel(PayloadFormat.Json);
            var xml = NewModel(PayloadFormat.Xml);

            foreach (var literal in new[] { "42", "-7", "1.5", "3000000000", "0.1" })
            {
                var members = string.Join(",", fields.Select(f => "\"" + f.Name + "\":" + literal));
                var jsonBody = "{\"TxnId\":\"T-1\",\"TxnDateTime\":\"2026-11-07T10:11:12Z\"," + members + "}";

                Extract(xml, XmlOf(AllFieldsAs(literal), "2026-11-07T10:11:12Z")).Should()
                    .Be(Extract(json, jsonBody), "literal {0}", literal);
            }
        }

        [Theory]
        [InlineData("en-GB")]
        [InlineData("de-DE")]
        [InlineData("tr-TR")]
        [InlineData("fr-FR")]
        [InlineData("")]
        public void TheXmlFormatIsCultureInvariantForNumbersAndDates(string culture)
        {
            var previous = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(culture);

                var json = NewModel(PayloadFormat.Json);
                var xml = NewModel(PayloadFormat.Xml);
                var values = AllFieldsAs("1234.5");

                Extract(xml, XmlOf(values, "2026-11-07T10:11:12Z")).Should()
                    .Be(Extract(json, JsonOf(values, "2026-11-07T10:11:12Z")));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void TheEntryIdentifierIsReadFromTheConfiguredXPath()
        {
            var xml = NewModel(PayloadFormat.Xml);
            var context = new EntityAnalysisModelJsonExtractor(xml, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "<Txn><TxnId>ENTRY-77</TxnId><TxnDateTime>2026-11-07T10:11:12Z</TxnDateTime></Txn>"u8]));

            context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be("ENTRY-77");
            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should()
                .Be(new DateTime(2026, 11, 7, 10, 11, 12, DateTimeKind.Utc));
        }

        [Fact]
        public void ANewDocumentIsAttachedForXmlAndNeverAJObject()
        {
            var xml = NewModel(PayloadFormat.Xml);
            var context = new EntityAnalysisModelJsonExtractor(xml, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "<Txn><TxnId>1</TxnId><TxnDateTime>2026-11-07T10:11:12Z</TxnDateTime></Txn>"u8]));

            context.EntityAnalysisModelInstanceEntryPayload.JObject.Should().BeNull();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.Should().NotBeNull();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.DocumentElement!.Name.Should().Be("Txn");
        }

        [Fact]
        public void AJsonModelNeverCarriesAnXmlDocument()
        {
            var json = NewModel(PayloadFormat.Json);
            var context = new EntityAnalysisModelJsonExtractor(json, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "{\"TxnId\":\"1\",\"TxnDateTime\":\"2026-11-07T10:11:12Z\"}"u8]));

            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.Should().BeNull();
            context.EntityAnalysisModelInstanceEntryPayload.JObject.Should().NotBeNull();
        }

        [Fact]
        public void ReferenceDateFromTheClockIgnoresTheBodyInXml()
        {
            var xml = NewModel(PayloadFormat.Xml);
            xml.References.ReferenceDatePayloadLocationTypeId = 3;

            var context = new EntityAnalysisModelJsonExtractor(xml, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "<Txn><TxnId>1</TxnId><TxnDateTime>1999-01-01T00:00:00Z</TxnDateTime></Txn>"u8]));

            context.EntityAnalysisModelInstanceEntryPayload.ReferenceDate.Should()
                .BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(30));
        }

        [Fact]
        public void AnInvalidXPathOnOneFieldLeavesTheOtherFieldsExtracted()
        {
            var xml = NewModel(PayloadFormat.Xml);

            xml.PublishSnapshot(new ModelSnapshotBuilder(xml.Snapshot)
            {
                EntityAnalysisModelRequestXPaths =
                [
                    new EntityAnalysisModelRequestXPath { Name = "Bad", XPath = "/Txn/[", DataTypeId = 1 },
                    new EntityAnalysisModelRequestXPath { Name = "Good", XPath = "/Txn/S", DataTypeId = 1 }
                ]
            }.Build());

            var context = new EntityAnalysisModelJsonExtractor(xml, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "<Txn><TxnId>1</TxnId><TxnDateTime>2026-11-07T10:11:12Z</TxnDateTime><S>kept</S></Txn>"u8]));

            context.EntityAnalysisModelInstanceEntryPayload.Payload.ContainsKey("Bad").Should().BeFalse();
            context.EntityAnalysisModelInstanceEntryPayload.Payload["Good"].AsString().Should().Be("kept");
        }

        [Fact]
        public void AMalformedXmlBodyThrowsAnXmlExceptionFromTheExtractor()
        {
            var xml = NewModel(PayloadFormat.Xml);

            var act = () => new EntityAnalysisModelJsonExtractor(xml, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "<Txn><TxnId>1</TxnId>"u8]));

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void AJsonBodySentToAnXmlModelIsRefusedAsMalformedXml()
        {
            var xml = NewModel(PayloadFormat.Xml);

            var act = () => new EntityAnalysisModelJsonExtractor(xml, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "{\"TxnId\":\"1\"}"u8]));

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void AnXmlBodySentToAJsonModelIsRefusedAsMalformedJson()
        {
            var json = NewModel(PayloadFormat.Json);

            var act = () => new EntityAnalysisModelJsonExtractor(json, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "<Txn><TxnId>1</TxnId></Txn>"u8]));

            act.Should().Throw<JsonException>();
        }

        [Fact]
        public void ADoctypeBodyIsRefusedByTheExtractorForAnXmlModel()
        {
            var xml = NewModel(PayloadFormat.Xml);

            var act = () => new EntityAnalysisModelJsonExtractor(xml, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(), TestLog.NoOp).CreateContext(new MemoryStream(
                [.. "<!DOCTYPE Txn [<!ENTITY a \"x\">]><Txn><TxnId>&a;</TxnId></Txn>"u8]));

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void TheFactoryChoosesTheAccessorFromTheModelFormat()
        {
            var json = NewModel(PayloadFormat.Json);
            var xml = NewModel(PayloadFormat.Xml);

            RequestAccessorFactory.Create(json, json.Snapshot, new MemoryStream([.. "{}"u8]))
                .Should().BeOfType<RequestJsonAccessor>();
            RequestAccessorFactory.Create(xml, xml.Snapshot, new MemoryStream([.. "<a/>"u8]))
                .Should().BeOfType<RequestXmlAccessor>();
        }

        [Fact]
        public void TheDefaultFormatOfAModelIsJson()
        {
            new EntityAnalysisModel().Flags.PayloadFormat.Should().Be(PayloadFormat.Json);
        }
    }
}