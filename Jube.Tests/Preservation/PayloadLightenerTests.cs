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

using System.Linq;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Preservation;
using Jube.Preservation.Models;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class PayloadLightenerTests
    {
        private static Payload Build(bool heavy)
        {
            return new Payload
            {
                ExhaustiveInstanceCsv =
                [
                    new ExhaustiveInstanceCsvExport
                    {
                        Dataset = new ExhaustiveInstanceCsv { Name = "csv" },
                        Rows = heavy ? [new ExhaustiveInstanceCsvRow()] : []
                    }
                ],
                ExhaustiveInstanceJson =
                [
                    new ExhaustiveInstanceJsonExport
                    {
                        Dataset = new ExhaustiveInstanceJson { Name = "json" },
                        Rows = heavy ? [new ExhaustiveInstanceJsonRow()] : []
                    }
                ],
                ExhaustiveInstanceDatasetUploadFile = heavy ? [new ExhaustiveInstanceDatasetUploadFile()] : [],
                EntityAnalysisModel =
                [
                    new EntityAnalysisModel
                    {
                        Name = "model",
                        ExhaustiveSearchInstance =
                        [
                            new ExhaustiveSearchInstance
                            {
                                Name = "search",
                                ExhaustiveSearchInstanceData = heavy ? [new ExhaustiveSearchInstanceData()] : [],
                                ExhaustiveSearchInstanceTrialInstance =
                                [
                                    new ExhaustiveSearchInstanceTrialInstance
                                    {
                                        ExhaustiveSearchInstancePromotedTrialInstancePredictedActual = heavy
                                            ? [new ExhaustiveSearchInstancePromotedTrialInstancePredictedActual()]
                                            : []
                                    }
                                ]
                            }
                        ]
                    }
                ]
            };
        }

        [Fact]
        public void ALightenedPayloadReadsAsOneBuiltWithTheLargeSwitchesOff()
        {
            var payload = Build(true);

            PayloadLightener.Lighten(payload);

            Jube.Preservation.Preservation.PayloadJson(payload).Should()
                .Be(Jube.Preservation.Preservation.PayloadJson(Build(false)));
        }

        [Fact]
        public void ALightenedSnapshotBodyReadsAsOneBuiltWithTheLargeSwitchesOff()
        {
            var body = JObject.Parse(Jube.Preservation.Preservation.PayloadJson(Build(true)));

            PayloadLightener.Lighten(body);

            JToken.DeepEquals(body, JObject.Parse(Jube.Preservation.Preservation.PayloadJson(Build(false)))).Should()
                .BeTrue();
        }

        [Fact]
        public void APayloadThatCarriesNothingStaysAsItIs()
        {
            var payload = new Payload();

            PayloadLightener.Lighten(payload);

            payload.ExhaustiveInstanceDatasetUploadFile.Should().BeNull();
            (payload.EntityAnalysisModel?.Any() ?? false).Should().BeFalse();
        }
    }
}
