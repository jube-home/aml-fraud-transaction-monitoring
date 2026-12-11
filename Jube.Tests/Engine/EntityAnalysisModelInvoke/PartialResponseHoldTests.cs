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
using System.Diagnostics;
using System.Linq;
using System.Text;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class PartialResponseHoldTests
    {
        private static readonly DateTime stamped = new(2026, 9, 23, 12, 0, 0, DateTimeKind.Utc);

        private static JObject PartialResponse(ResponseHold? hold)
        {
            var model = new EntityAnalysisModel { Instance = { TenantRegistryId = 7, Guid = Guid.NewGuid() } };

            var context = new Context
            {
                EntityAnalysisModel = model,
                Snapshot = new ModelSnapshotBuilder(model.Snapshot).Build(),
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    Activation = new PooledDictionary<string, EntityModelActivationRulePayload>(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    ReferenceDate = stamped,
                    ResponseElevation = new ResponseElevation { Value = 4, Name = "Level 4" },
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    Hold = hold
                },
                Environment = TestDynamicEnvironment.Create(),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp
            };

            var json = BuildJsonResponses.BuildPartialResponsePayloadJson(context, new JsonSerializer());

            using var reader = new JsonTextReader(new System.IO.StringReader(Encoding.UTF8.GetString(json)));
            reader.DateParseHandling = DateParseHandling.None;

            return JObject.Load(reader);
        }

        private static ResponseHold Stamp(ResponseHoldState state)
        {
            return new ResponseHold
            {
                StateId = (int)state,
                RangeId = 41,
                RangeName = "Level 4",
                RangeMinimum = 4,
                RangeMaximum = 4,
                Elevation = 4,
                StampedDate = stamped,
                Legs = [new ResponseHoldLeg { KindId = (int)ResponseHoldLegKind.Webhook }]
            };
        }

        [Fact]
        public void APartialResponseSaysThePaymentIsHeld()
        {
            var hold = PartialResponse(Stamp(ResponseHoldState.Held))["Hold"];

            hold.Should().NotBeNull();
            hold!["StateId"]!.Value<int>().Should().Be((int)ResponseHoldState.Held);
            hold["State"]!.Value<string>().Should().Be("Held");
            hold["RangeName"]!.Value<string>().Should().Be("Level 4");
            hold["Elevation"]!.Value<int>().Should().Be(4);
            hold["StampedDate"]!.Value<string>().Should().Be("2026-09-23T12:00:00Z");
        }

        [Fact]
        public void APartialResponseOfADeclineSaysDeclined()
        {
            var hold = PartialResponse(Stamp(ResponseHoldState.Declined))["Hold"];

            hold.Should().NotBeNull();
            hold!["StateId"]!.Value<int>().Should().Be((int)ResponseHoldState.Declined);
            hold["State"]!.Value<string>().Should().Be("Declined");
        }

        [Fact]
        public void APartialResponseCarriesNoRangeConfigurationOrDispatchDetailOfTheHold()
        {
            var hold = (JObject?)PartialResponse(Stamp(ResponseHoldState.Held))["Hold"];

            hold.Should().NotBeNull();
            hold!.Properties().Select(s => s.Name).Should()
                .BeEquivalentTo("StateId", "State", "RangeName", "Elevation", "StampedDate");
        }

        [Fact]
        public void APartialResponseWithNoHoldCarriesNoHoldMember()
        {
            var response = PartialResponse(null);

            response.Property("Hold", StringComparison.OrdinalIgnoreCase).Should().BeNull();
            response["ResponseElevation"]!["Name"]!.Value<string>().Should().Be("Level 4");
        }
    }
}
