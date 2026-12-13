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
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Logs;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.ResponseTime;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.AdvancedAnalytics.Models;
using Jube.Engine.Exhaustive.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Ingestion.Support;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Models.Payload
{
    [Trait("Category", "Unit")]
    public sealed class BuildPartialResponseContractAuditTests
    {
        private static readonly DateTime stamp = new(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);

        private static string[] Names(JObject json)
        {
            return [.. json.Properties().Select(s => s.Name)];
        }

        [Fact]
        public void AnEmptySnapshotGivesTheSixHeaderMembersAnEmptyPayloadAndTheTaskPerformance()
        {
            var (json, _) = PartialResponseHarness.Build(payload: p => p.ResponseElevation =
                new ResponseElevation { Value = 4 });

            Names(json).Should().Equal("CreatedDate", "EntityAnalysisModelInstanceEntryGuid", "EntityInstanceEntryId",
                "ReferenceDate", "ResponseElevation", "ImplicitAsyncTimedOut", "Payload", "invokeTaskPerformance");
            ((JObject)json["Payload"]!).Properties().Should().BeEmpty();
            json["ImplicitAsyncTimedOut"]!.Type.Should().Be(JTokenType.Boolean);
            json["ImplicitAsyncTimedOut"]!.Value<bool>().Should().BeFalse();
            json["EntityInstanceEntryId"]!.Value<string>().Should().Be("T-1");
            json["ReferenceDate"]!.Value<string>().Should().StartWith("2024-06-15T11:00:00");
            json["ResponseElevation"]!["Value"]!.Value<double>().Should().Be(4);
            Names((JObject)json["invokeTaskPerformance"]!).Should().Equal("totalDurationMicroseconds", "memory");
        }

        [Fact]
        public void OnlyRequestPathsFlaggedForTheResponseAppearInThePayloadWithTheirOwnJsonTypes()
        {
            var (json, bytes) = PartialResponseHarness.Build(
                snapshot: s => s.EntityAnalysisModelRequestXPaths =
                [
                    new EntityAnalysisModelRequestXPath { Name = "S", ResponsePayload = true },
                    new EntityAnalysisModelRequestXPath { Name = "I", ResponsePayload = true },
                    new EntityAnalysisModelRequestXPath { Name = "D", ResponsePayload = true },
                    new EntityAnalysisModelRequestXPath { Name = "B", ResponsePayload = true },
                    new EntityAnalysisModelRequestXPath { Name = "T", ResponsePayload = true },
                    new EntityAnalysisModelRequestXPath { Name = "Hidden", ResponsePayload = false },
                    new EntityAnalysisModelRequestXPath { Name = "Absent", ResponsePayload = true }
                ],
                payload: p =>
                {
                    p.Payload.Add("S", "text");
                    p.Payload.Add("I", 42);
                    p.Payload.Add("D", 123.45);
                    p.Payload.Add("B", true);
                    p.Payload.Add("T", stamp);
                    p.Payload.Add("Hidden", "secret");
                });

            var body = (JObject)json["Payload"]!;

            Names(body).Should().Equal("S", "I", "D", "B", "T");
            body["S"]!.Type.Should().Be(JTokenType.String);
            body["I"]!.Type.Should().Be(JTokenType.Integer);
            body["I"]!.Value<int>().Should().Be(42);
            body["D"]!.Type.Should().Be(JTokenType.Float);
            body["D"]!.Value<double>().Should().Be(123.45);
            body["B"]!.Type.Should().Be(JTokenType.Boolean);
            body["T"]!.Value<string>().Should().Be("2024-06-15T12:00:00.0000000Z");
            Encoding.UTF8.GetString(bytes).Should().NotContain("secret");
        }

        [Fact]
        public void EachNumericSectionCarriesOnlyTheItemsFlaggedForTheResponse()
        {
            var (json, bytes) = PartialResponseHarness.Build(
                snapshot: s =>
                {
                    s.ModelAbstractionRules =
                    [
                        new EntityAnalysisModelAbstractionRule { Name = "A1", ResponsePayload = true },
                        new EntityAnalysisModelAbstractionRule { Name = "A2", ResponsePayload = false }
                    ];
                    s.ModelTtlCounters =
                    [
                        new EntityAnalysisModelTtlCounter { Name = "C1", ResponsePayload = true },
                        new EntityAnalysisModelTtlCounter { Name = "C2", ResponsePayload = false }
                    ];
                    s.EntityAnalysisModelSanctions =
                    [
                        new EntityAnalysisModelSanction { Name = "S1", ResponsePayload = true },
                        new EntityAnalysisModelSanction { Name = "S2", ResponsePayload = false }
                    ];
                    s.EntityAnalysisModelAbstractionCalculations =
                    [
                        new EntityAnalysisModelAbstractionCalculation { Name = "X1", ResponsePayload = true },
                        new EntityAnalysisModelAbstractionCalculation { Name = "X2", ResponsePayload = false }
                    ];
                },
                payload: p =>
                {
                    p.Abstraction.Add("A1", 1.5);
                    p.Abstraction.Add("A2", 9);
                    p.TtlCounter.Add("C1", 2);
                    p.TtlCounter.Add("C2", 9);
                    p.Sanction.Add("S1", 0);
                    p.Sanction.Add("S2", 9);
                    p.AbstractionCalculation.Add("X1", 3.25);
                    p.AbstractionCalculation.Add("X2", 9);
                });

            json["Abstraction"]!.ToString(Newtonsoft.Json.Formatting.None).Should().Be("""{"A1":1.5}""");
            json["TtlCounter"]!.ToString(Newtonsoft.Json.Formatting.None).Should().Be("""{"C1":2.0}""");
            json["Sanction"]!.ToString(Newtonsoft.Json.Formatting.None).Should().Be("""{"S1":0.0}""");
            json["AbstractionCalculation"]!.ToString(Newtonsoft.Json.Formatting.None).Should().Be("""{"X1":3.25}""");
            var text = Encoding.UTF8.GetString(bytes);
            text.Should().NotContain("A2").And.NotContain("C2").And.NotContain("S2").And.NotContain("X2");
        }

        [Fact]
        public void AnActivationRuleIsReturnedOnlyWhenFlaggedAndOnlyWhenItActivated()
        {
            var (activated, _) = PartialResponseHarness.Build(snapshot: Snapshot, payload: p =>
            {
                p.Activation.Add("Shown", new EntityModelActivationRulePayload { Visible = true });
                p.Activation.Add("Quiet", new EntityModelActivationRulePayload { Visible = true });
            });
            var (notActivated, _) = PartialResponseHarness.Build(snapshot: Snapshot);

            Names((JObject)activated["Activation"]!).Should().Equal("Shown");
            activated["Activation"]!["Shown"]!["Visible"]!.Value<bool>().Should().BeTrue();
            notActivated["Activation"].Should().NotBeNull();
            ((JObject)notActivated["Activation"]!).Properties().Should().BeEmpty();

            return;

            void Snapshot(Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ModelSnapshotBuilder s)
            {
                s.ModelActivationRules =
                [
                    new EntityAnalysisModelActivationRule { Name = "Shown", ResponsePayload = true },
                    new EntityAnalysisModelActivationRule { Name = "Quiet", ResponsePayload = false }
                ];
            }
        }

        [Fact]
        public void NoSectionAppearsWhenNothingIsFlaggedForTheResponseEvenIfTheEngineProducedValues()
        {
            var (json, _) = PartialResponseHarness.Build(
                snapshot: s =>
                {
                    s.ModelAbstractionRules = [new EntityAnalysisModelAbstractionRule { Name = "A" }];
                    s.ModelTtlCounters = [new EntityAnalysisModelTtlCounter { Name = "C" }];
                    s.EntityAnalysisModelSanctions = [new EntityAnalysisModelSanction { Name = "S" }];
                    s.EntityAnalysisModelAbstractionCalculations =
                        [new EntityAnalysisModelAbstractionCalculation { Name = "X" }];
                    s.ExhaustiveModels = [new ExhaustiveSearchInstance { Name = "E" }];
                    s.AdvancedAnalyticsModels = [new AdvancedAnalyticsModel { Name = "M" }];
                    s.ModelActivationRules = [new EntityAnalysisModelActivationRule { Name = "R" }];
                    s.KvpDictionaries = new System.Collections.Generic.Dictionary<int, EntityAnalysisModelDictionary>
                    {
                        [1] = new() { Name = "K" }
                    };
                },
                payload: p =>
                {
                    p.Abstraction.Add("A", 1);
                    p.TtlCounter.Add("C", 1);
                    p.Sanction.Add("S", 1);
                    p.AbstractionCalculation.Add("X", 1);
                    p.ExhaustiveAdaptation.Add("E", 1);
                    p.AdvancedAnalyticsAdaptation.Add("M", 1);
                    p.Activation.Add("R", new EntityModelActivationRulePayload { Visible = true });
                    p.Dictionary.Add("K", 1);
                });

            foreach (var member in new[]
                     {
                         "Abstraction", "TtlCounter", "Sanction", "AbstractionCalculation", "HttpAdaptation",
                         "ExhaustiveAdaptation", "AdvancedAnalyticsAdaptation", "Activation", "Dictionary"
                     })
            {
                json.Property(member).Should().BeNull(member);
            }
        }

        [Fact]
        public void EveryFlaggedKindIsPresentInTheDocumentedOrderWithItsNumericShape()
        {
            var (json, _) = PartialResponseHarness.Build(
                snapshot: s =>
                {
                    s.EntityAnalysisModelRequestXPaths =
                        [new EntityAnalysisModelRequestXPath { Name = "S", ResponsePayload = true }];
                    s.KvpDictionaries = new System.Collections.Generic.Dictionary<int, EntityAnalysisModelDictionary>
                    {
                        [1] = new() { Name = "K", ResponsePayload = true }
                    };
                    s.ModelTtlCounters = [new EntityAnalysisModelTtlCounter { Name = "C", ResponsePayload = true }];
                    s.EntityAnalysisModelSanctions =
                        [new EntityAnalysisModelSanction { Name = "N", ResponsePayload = true }];
                    s.ModelAbstractionRules =
                        [new EntityAnalysisModelAbstractionRule { Name = "A", ResponsePayload = true }];
                    s.EntityAnalysisModelAbstractionCalculations =
                        [new EntityAnalysisModelAbstractionCalculation { Name = "X", ResponsePayload = true }];
                    s.EntityAnalysisModelAdaptations =
                        [new EntityAnalysisModelHttpAdaptation(1, false, 1000) { Name = "H", ResponsePayload = true }];
                    s.ExhaustiveModels = [new ExhaustiveSearchInstance { Name = "E", ResponsePayload = true }];
                    s.AdvancedAnalyticsModels = [new AdvancedAnalyticsModel { Name = "M", ResponsePayload = true }];
                    s.ModelActivationRules =
                        [new EntityAnalysisModelActivationRule { Name = "R", ResponsePayload = true }];
                },
                payload: p =>
                {
                    p.Payload.Add("S", "x");
                    p.Dictionary.Add("K", 1000);
                    p.TtlCounter.Add("C", 2);
                    p.Sanction.Add("N", 0);
                    p.Abstraction.Add("A", 1.5);
                    p.AbstractionCalculation.Add("X", 3.25);
                    p.HttpAdaptation.Add("H", new Jube.HttpAdaptationProtocol.Adaptation { Value = 0.9 });
                    p.ExhaustiveAdaptation.Add("E", 0.75);
                    p.AdvancedAnalyticsAdaptation.Add("M", 0.5);
                    p.Activation.Add("R", new EntityModelActivationRulePayload { Visible = true });
                    p.CreateCase = new CreateCase { CaseKey = "K" };
                    var logs = new InvocationLog();
                    logs.AddEntry(new InvocationLogEntry { Message = "m" });
                    p.Logs = logs;
                    p.ResponseTimePipeline = new ResponseTimePipeline();
                },
                model: m => m.Flags.EnableLogsInResponse = true);

            Names(json).Should().Equal("CreatedDate", "EntityAnalysisModelInstanceEntryGuid", "EntityInstanceEntryId",
                "ReferenceDate", "ResponseElevation", "ImplicitAsyncTimedOut", "CreateCase", "Payload", "Dictionary",
                "TtlCounter", "Sanction", "Abstraction", "AbstractionCalculation", "HttpAdaptation",
                "ExhaustiveAdaptation", "AdvancedAnalyticsAdaptation", "Activation", "invokeTaskPerformance", "logs",
                "responseTimePipeline");
            json["HttpAdaptation"]!["H"]!.Type.Should().Be(JTokenType.Float);
            json["HttpAdaptation"]!["H"]!.Value<double>().Should().Be(0.9);
            json["Dictionary"]!["K"]!.Value<double>().Should().Be(1000.0);
            json["ExhaustiveAdaptation"]!["E"]!.Value<double>().Should().Be(0.75);
            json["AdvancedAnalyticsAdaptation"]!["M"]!.Value<double>().Should().Be(0.5);
        }

        [Theory]
        [InlineData(false, false, false, false)]
        [InlineData(true, false, true, false)]
        [InlineData(false, true, false, true)]
        [InlineData(true, true, true, true)]
        public void TheStagesAndLogsMembersFollowTheTraceAndLogFlags(bool enableTrace, bool enableLogs,
            bool expectStages, bool expectLogs)
        {
            var (json, _) = PartialResponseHarness.Build(
                payload: p =>
                {
                    p.InvokeTaskPerformance = new InvokeTaskPerformance
                    {
                        TotalDurationMicroseconds = 10, Stages = new InvokeStagePerformance()
                    };
                    var logs = new InvocationLog();
                    logs.AddEntry(new InvocationLogEntry { Message = "m" });
                    p.Logs = logs;
                },
                model: m =>
                {
                    m.Flags.EnableTrace = enableTrace;
                    m.Flags.EnableLogsInResponse = enableLogs;
                });

            (json["invokeTaskPerformance"]!["stages"] != null).Should().Be(expectStages);
            (json["logs"] != null).Should().Be(expectLogs);
        }

        [Fact]
        public void LogsAreOmittedWhenFlaggedButNullAndPipelineAndWrapperStatsOnlyWhenPresent()
        {
            var (without, _) = PartialResponseHarness.Build(model: m => m.Flags.EnableLogsInResponse = true);
            var (with, _) = PartialResponseHarness.Build(payload: p =>
            {
                p.ResponseTimePipeline = new ResponseTimePipeline();
                p.InvokeTaskPerformance = new InvokeTaskPerformance { TaskWrapperStats = new TaskWrapperStats() };
            });

            without["logs"].Should().BeNull();
            without["responseTimePipeline"].Should().BeNull();
            without["invokeTaskPerformance"]!["taskWrapperStats"].Should().BeNull();
            with["responseTimePipeline"].Should().NotBeNull();
            with["invokeTaskPerformance"]!["taskWrapperStats"].Should().NotBeNull();
        }

        [Fact]
        public void
            AnInlineFunctionFlaggedForTheResponseCarriesItsValueWithTheMatchingJsonTypeAndOneNotFlaggedIsNeverAMember()
        {
            var text = Body(p => p.Payload.Add("F", "x"));
            var integer = Body(p => p.Payload.Add("F", 3));
            var number = Body(p => p.Payload.Add("F", 2.5));
            var boolean = Body(p => p.Payload.Add("F", false));
            var date = Body(p => p.Payload.Add("F", stamp));

            text["F"]!.Type.Should().Be(JTokenType.String);
            text["F"]!.Value<string>().Should().Be("x");
            integer["F"]!.Type.Should().Be(JTokenType.Integer);
            number["F"]!.Type.Should().Be(JTokenType.Float);
            number["F"]!.Value<double>().Should().Be(2.5);
            boolean["F"]!.Type.Should().Be(JTokenType.Boolean);
            boolean["F"]!.Value<bool>().Should().BeFalse();
            date["F"]!.Value<string>().Should().Be("2024-06-15T12:00:00.0000000Z");
            new[] { text, integer, number, boolean, date }.Should().OnlyContain(o => o.Property("G") == null);

            return;

            JObject Body(Action<EntityAnalysisModelInstanceEntryPayload> add)
            {
                var (json, _) = PartialResponseHarness.Build(
                    snapshot: s => s.EntityAnalysisModelInlineFunctions =
                    [
                        new EntityAnalysisModelInlineFunction { Name = "F", ResponsePayload = true },
                        new EntityAnalysisModelInlineFunction { Name = "G", ResponsePayload = false }
                    ],
                    payload: p =>
                    {
                        add(p);
                        p.Payload.Add("G", "hidden");
                    });

                return (JObject)json["Payload"]!;
            }
        }

        [Fact]
        public void TheResponseElevationMemberKeepsMastersMembersWithTheirPascalCaseNamesAndJsonTypes()
        {
            var (json, _) = PartialResponseHarness.Build(payload: p => p.ResponseElevation = new ResponseElevation
            {
                Value = 4, Redirect = "https://r", ForeColor = "#fff", BackColor = "#000", Content = "c"
            });
            var (named, _) = PartialResponseHarness.Build(payload: p => p.ResponseElevation = new ResponseElevation
            {
                Value = 4, Name = "High"
            });

            var elevation = (JObject)json["ResponseElevation"]!;
            elevation["Value"]!.Type.Should().Be(JTokenType.Float);
            elevation["Value"]!.Value<double>().Should().Be(4.0);
            elevation["Redirect"]!.Value<string>().Should().Be("https://r");
            elevation["ForeColor"]!.Value<string>().Should().Be("#fff");
            elevation["BackColor"]!.Value<string>().Should().Be("#000");
            elevation["Content"]!.Value<string>().Should().Be("c");
            elevation["CreatedDate"].Should().NotBeNull();
            Names(elevation).Where(w => w != "Name").Should()
                .BeEquivalentTo("Value", "Redirect", "ForeColor", "BackColor", "Content", "CreatedDate");
            ((JObject)named["ResponseElevation"]!)["Name"]!.Value<string>().Should().Be("High");
        }
    }
}