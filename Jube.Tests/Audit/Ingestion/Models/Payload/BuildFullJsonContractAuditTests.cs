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
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Helpers;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.AsyncInvocationCallbackToken;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Logs;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.ResponseTime;
using Jube.Engine.Helpers;
using Jube.Test.Audit.Ingestion.Support;
using Newtonsoft.Json.Linq;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.Models.Payload
{
    [Trait("Category", "Unit")]
    public sealed class BuildFullJsonContractAuditTests
    {
        private static readonly string[] masterMembersInOrder =
        [
            "payload", "responseElevation", "entityAnalysisModelInstanceName", "r", "createdDate",
            "entityAnalysisModelGuid", "entityAnalysisModelName", "entityAnalysisModelInstanceGuid",
            "entityAnalysisModelInstanceEntryGuid", "entityInstanceEntryId", "responseElevationLimit", "referenceDate",
            "entityAnalysisModelReprocessingRuleInstanceId", "archiveEnqueueDate", "matchedGatewayRule",
            "prevailingEntityAnalysisModelActivationRuleId", "prevailingEntityAnalysisModelActivationRuleName",
            "entityAnalysisModelActivationRuleCount", "dictionary", "ttlCounter", "sanction", "abstraction",
            "abstractionCalculation", "httpAdaptation", "exhaustiveAdaptation", "activation", "createCase", "tag",
            "logs", "invokeTaskPerformance", "responseTimePipeline", "isSampled", "implicitAsyncTimedOut",
            "advancedAnalyticsAdaptation", "exhaustiveAdaptationDetail", "advancedAnalyticsAdaptationDetail"
        ];

        private static EntityAnalysisModelInstanceEntryPayload NewPayload()
        {
            var model = new EntityAnalysisModel { Instance = { TenantRegistryId = 1, Guid = Guid.NewGuid() } };

            return EntityAnalysisModelInstanceEntryPayloadHelpers.Create(model);
        }

        private static JObject Build(EntityAnalysisModelInstanceEntryPayload payload)
        {
            var json = BuildJsonResponses.BuildFullJson(payload, new JsonSerializationHelper().ArchiveJsonSerializer);

            return ResponseJson.Parse(json);
        }

        private static EntityAnalysisModelInstanceEntryPayload FullyPopulatedPayload()
        {
            var payload = NewPayload();
            payload.Payload = new DictionaryNoBoxing<string>();
            payload.Payload.Add("S", "text");
            payload.ResponseElevation = new ResponseElevation { Value = 4 };
            payload.EntityAnalysisModelInstanceName = "I";
            payload.EntityAnalysisModelName = "N";
            payload.EntityInstanceEntryId = "E-1";
            payload.CreateCase = new CreateCase { CaseKey = "K" };
            payload.Tag = ["t"];
            var logs = new InvocationLog();
            logs.AddEntry(new InvocationLogEntry { Message = "m" });
            payload.Logs = logs;
            payload.ResponseTimePipeline = new ResponseTimePipeline();
            payload.EntityAnalysisModelReprocessingRuleInstanceId = 5;
            payload.PrevailingEntityAnalysisModelActivationRuleId = 7;
            payload.PrevailingEntityAnalysisModelActivationRuleName = "R";
            payload.Dictionary.Add("K", 1);
            payload.TtlCounter.Add("C", 1);
            payload.Sanction.Add("S", 1);
            payload.Abstraction.Add("A", 1);
            payload.AbstractionCalculation.Add("X", 1);
            payload.ExhaustiveAdaptation.Add("E", 1);
            payload.AdvancedAnalyticsAdaptation.Add("M", 1);
            payload.Activation.Add("Rule", new EntityModelActivationRulePayload { Visible = true });
            payload.HttpAdaptation.Add("H", new Jube.HttpAdaptationProtocol.Adaptation { Value = 1 });
            payload.ExhaustiveAdaptationDetail.Add("E", new Jube.HttpAdaptationProtocol.Adaptation { Value = 1 });
            payload.AdvancedAnalyticsAdaptationDetail.Add("M",
                new Jube.HttpAdaptationProtocol.Adaptation { Value = 1 });

            return payload;
        }

        [Fact]
        public void TheFullResponseCarriesTheThirtySixMasterMembersInMasterOrder()
        {
            var names = Build(FullyPopulatedPayload()).Properties().Select(s => s.Name).ToArray();

            names.Where(w => masterMembersInOrder.Contains(w)).Should().Equal(masterMembersInOrder);
        }

        [Fact]
        public void EveryMemberAddedSinceMasterIsAppendedAfterTheLastMasterMember()
        {
            var names = Build(FullyPopulatedPayload()).Properties().Select(s => s.Name).ToArray();
            var lastMaster = Array.IndexOf(names, "advancedAnalyticsAdaptationDetail");

            names.Select((name, index) => (name, index))
                .Where(w => !masterMembersInOrder.Contains(w.name))
                .Should().OnlyContain(o => o.index > lastMaster);
        }

        [Fact]
        public void NullMembersAreOmittedAndDefaultValuedMembersAreWrittenAsLiterals()
        {
            var json = Build(NewPayload());

            foreach (var omitted in new[]
                     {
                         "createCase", "logs", "responseTimePipeline", "entityAnalysisModelInstanceName",
                         "prevailingEntityAnalysisModelActivationRuleName",
                         "prevailingEntityAnalysisModelActivationRuleId",
                         "entityAnalysisModelReprocessingRuleInstanceId"
                     })
            {
                json.Property(omitted).Should().BeNull(omitted);
            }

            json["r"]!.Type.Should().Be(JTokenType.Float);
            json["r"]!.Value<double>().Should().Be(0.0);
            json["matchedGatewayRule"]!.Type.Should().Be(JTokenType.Boolean);
            json["matchedGatewayRule"]!.Value<bool>().Should().BeFalse();
            json["isSampled"]!.Type.Should().Be(JTokenType.Boolean);
            json["implicitAsyncTimedOut"]!.Value<bool>().Should().BeFalse();
            json["entityAnalysisModelActivationRuleCount"]!.Type.Should().Be(JTokenType.Integer);
            json["entityAnalysisModelActivationRuleCount"]!.Value<int>().Should().Be(0);
            json["responseElevationLimit"]!.Type.Should().Be(JTokenType.Float);
            json["responseElevationLimit"]!.Value<double>().Should().Be(0.0);
        }

        [Fact]
        public void ThePayloadKeepsItsOriginalKeyCasingAndWritesEachValueWithItsOwnJsonType()
        {
            var payload = NewPayload();
            var guid = Guid.NewGuid();
            payload.Payload = new DictionaryNoBoxing<string>();
            payload.Payload.Add("S", "text");
            payload.Payload.Add("I", 42);
            payload.Payload.Add("D", 123.45);
            payload.Payload.Add("B", true);
            payload.Payload.Add("T", new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            payload.Payload.TryAdd("G", guid);

            var body = (JObject)Build(payload)["payload"]!;

            body["S"]!.Type.Should().Be(JTokenType.String);
            body["S"]!.Value<string>().Should().Be("text");
            body["I"]!.Type.Should().Be(JTokenType.Integer);
            body["I"]!.Value<int>().Should().Be(42);
            body["D"]!.Type.Should().Be(JTokenType.Float);
            body["D"]!.Value<double>().Should().Be(123.45);
            body["B"]!.Type.Should().Be(JTokenType.Boolean);
            body["B"]!.Value<bool>().Should().BeTrue();
            body["T"]!.Value<string>().Should().Be("2024-06-15T12:00:00.0000000Z");
            body["G"]!.Value<string>().Should().Be(guid.ToString());
        }

        [Fact]
        public void TheNumericAndActivationSectionsKeepTheirKeysAndValues()
        {
            var payload = NewPayload();
            payload.Abstraction.Add("A", 1.5);
            payload.TtlCounter.Add("C", 2);
            payload.Sanction.Add("S", 0);
            payload.Dictionary.Add("K", 1000);
            payload.AbstractionCalculation.Add("X", 3.25);
            payload.ExhaustiveAdaptation.Add("E", 0.75);
            payload.AdvancedAnalyticsAdaptation.Add("M", 0.5);
            payload.Activation.Add("Rule", new EntityModelActivationRulePayload { Visible = true });
            payload.ResponseElevation = new ResponseElevation
            {
                Value = 4, Content = "c", Redirect = "r", ForeColor = "#fff", BackColor = "#000"
            };

            var json = Build(payload);

            json["abstraction"]!["A"]!.Value<double>().Should().Be(1.5);
            json["ttlCounter"]!["C"]!.Value<double>().Should().Be(2.0);
            json["sanction"]!["S"]!.Value<double>().Should().Be(0.0);
            json["dictionary"]!["K"]!.Value<double>().Should().Be(1000.0);
            json["abstractionCalculation"]!["X"]!.Value<double>().Should().Be(3.25);
            json["exhaustiveAdaptation"]!["E"]!.Value<double>().Should().Be(0.75);
            json["advancedAnalyticsAdaptation"]!["M"]!.Value<double>().Should().Be(0.5);
            json["activation"]!["Rule"]!["visible"]!.Value<bool>().Should().BeTrue();
            json["responseElevation"]!["value"]!.Value<double>().Should().Be(4.0);
            json["responseElevation"]!["content"]!.Value<string>().Should().Be("c");
            json["responseElevation"]!["redirect"]!.Value<string>().Should().Be("r");
            json["responseElevation"]!["foreColor"]!.Value<string>().Should().Be("#fff");
            json["responseElevation"]!["backColor"]!.Value<string>().Should().Be("#000");
            json["responseElevation"]!["createdDate"].Should().NotBeNull();
        }

        [Fact]
        public void TheAsyncCallbackTokenSerialisesToExactlyTheEntryGuidWithNoByteOrderMark()
        {
            var token = new AsyncInvocationCallbackToken
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.Parse("8e03978e-40d5-43e8-bc93-6894a57f9324")
            };

            var bytes = BuildJsonResponses.BuildFullJson(token, new JsonSerializationHelper().ArchiveJsonSerializer);

            Encoding.UTF8.GetString(bytes).Should()
                .Be("""{"entityAnalysisModelInstanceEntryGuid":"8e03978e-40d5-43e8-bc93-6894a57f9324"}""");
            bytes.Take(3).Should().NotEqual([0xEF, 0xBB, 0xBF]);
        }

        [Fact]
        public void MembersAddedSinceMasterAreAbsentUnlessTheirFeatureIsUsedExceptTheOutcomeId()
        {
            var json = Build(NewPayload());

            foreach (var member in new[]
                     {
                         "hold", "shadowActivation", "sanctionMatch", "thresholdBreach", "graph", "svirfd"
                     })
            {
                json.Property(member).Should().BeNull(member);
            }

            json["responseElevationOutcomeId"].Should().NotBeNull();
        }

        [Fact]
        public void TheGraphAndSvirfdMembersAppearOnlyWhenTheModelArchivesThem()
        {
            var payload = NewPayload();
            payload.Graph.Add("NotArchived", new GraphRecallProtocol.GraphEntity { ReportTable = false });
            payload.Svirfd.Add("NotArchived", null);

            var withoutArchived = Build(payload);

            payload.Graph.Add("Archived", new GraphRecallProtocol.GraphEntity { ReportTable = true });
            payload.SvirfdArchiveNames.Add("NotArchived");

            var withArchived = Build(payload);

            withoutArchived.Property("graph").Should().BeNull();
            withoutArchived.Property("svirfd").Should().BeNull();
            ((JObject)withArchived["graph"]!).Properties().Select(s => s.Name).Should().Equal("Archived");
            withArchived["svirfd"]!.Type.Should().Be(JTokenType.Object);
            ((JObject)withArchived["svirfd"]!).Count.Should().Be(0);
        }
    }
}