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
using FluentAssertions;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Dto.Options;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.ArchiveKeyLookup
{
    [Trait("Category", "Unit")]
    public sealed class ArchiveKeyKindDescriptorTests
    {
        [Fact]
        public void EveryKindThatWritesKeysHasOneDescriptorAndTheEntryKeyHasNone()
        {
            var writers = Enum.GetValues<ArchiveKeySourceKind>().Where(k => k != ArchiveKeySourceKind.EntryKey)
                .ToList();

            writers.Should().HaveCount(8);

            foreach (var kind in writers)
            {
                ArchiveKeyKindDescriptor.TryFor(kind).Should().NotBeNull($"{kind} has no descriptor");
            }

            ArchiveKeyKindDescriptor.All.Select(d => d.Kind).Should().BeEquivalentTo(writers);
            ArchiveKeyKindDescriptor.TryFor(ArchiveKeySourceKind.EntryKey).Should().BeNull();
        }

        [Theory]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, ArchiveKeyProcessingType.Payload, 1)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelInlineScript, ArchiveKeyProcessingType.Payload, 1)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelInlineFunction, ArchiveKeyProcessingType.InlineFunction,
            3)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule, ArchiveKeyProcessingType.AbstractionRule,
            5)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter, ArchiveKeyProcessingType.TtlCounter, 13)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelAbstractionCalculation,
            ArchiveKeyProcessingType.AbstractionCalculation, 6)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, ArchiveKeyProcessingType.HttpAdaptation,
            9)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelActivationRule, ArchiveKeyProcessingType.ActivationRule,
            11)]
        public void TheProcessingTypeIsWhatTheEngineWriteSiteWrites(ArchiveKeySourceKind kind,
            ArchiveKeyProcessingType expected, byte literal)
        {
            var descriptor = ArchiveKeyKindDescriptor.For(kind);

            descriptor.ProcessingType.Should().Be(expected);
            descriptor.ProcessingTypeId.Should().Be(literal);
        }

        [Theory]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, "payload.N", ArchiveKeyExtraction.Value)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelInlineScript, "payload.N", ArchiveKeyExtraction.Value)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelInlineFunction, "payload.N", ArchiveKeyExtraction.Value)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule, "abstraction.N",
            ArchiveKeyExtraction.Value)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelAbstractionCalculation, "abstractionCalculation.N",
            ArchiveKeyExtraction.Value)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter, "ttlCounter.N", ArchiveKeyExtraction.Value)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, "httpAdaptation.N.value",
            ArchiveKeyExtraction.Value)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelActivationRule, "activation.N",
            ArchiveKeyExtraction.Presence)]
        public void TheJsonPathAndExtractionFollowTheArchivedJson(ArchiveKeySourceKind kind, string path,
            ArchiveKeyExtraction extraction)
        {
            var field = ArchiveKeyField.Of(kind, Guid.NewGuid(), "N", 1, true, null);

            field.JsonPath.Should().Be(path);
            field.SelectTokenPath.Should().Be(path);
            field.Extraction.Should().Be(extraction);
            field.PathSegments.Should().Equal(path.Split('.'));
        }

        [Fact]
        public void AFieldNameThatIsNotATokenIsKeyedAsItsTokenInTheMiddleOfAHttpAdaptationPath()
        {
            ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, Guid.NewGuid(), "My-Score",
                null, true, null).SelectTokenPath.Should().Be("httpAdaptation.My_Score.value");
        }

        [Fact]
        public void TheValueColumnIsFixedForNonPayloadKindsAndFollowsTheDataTypeForPayloadKinds()
        {
            ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, Guid.NewGuid(), "N", 2, true,
                null).Column.Should().Be(ArchiveKeyValueColumn.Integer);
            ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter, Guid.NewGuid(), "N", 1, true,
                null).Column.Should().Be(ArchiveKeyValueColumn.Long);
            ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, Guid.NewGuid(), "N", 1, true,
                null).Column.Should().Be(ArchiveKeyValueColumn.Float);
            ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelActivationRule, Guid.NewGuid(), "N", 1, true,
                null).Column.Should().Be(ArchiveKeyValueColumn.Boolean);
        }

        [Fact]
        public void AnHttpAdaptationAndAnActivationRuleFieldResolveFromAnArchivedPayloadThroughTheCasePagePath()
        {
            var archive = JObject.Parse("""
                                        {
                                          "payload": { "AccountId": "A1" },
                                          "httpAdaptation": { "Device_Risk": { "value": 0.25 } },
                                          "activation": { "Review": { "visible": true } }
                                        }
                                        """);

            var http = ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, Guid.NewGuid(),
                "Device Risk", null, true, null);
            var activation = ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelActivationRule,
                Guid.NewGuid(), "Review", null, true, null);

            archive.SelectToken(http.SelectTokenPath)!.Value<double>().Should().Be(0.25);
            archive.SelectToken(activation.SelectTokenPath).Should().BeOfType<JObject>();
            archive.SelectToken(ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelActivationRule,
                Guid.NewGuid(), "Other", null, true, null).SelectTokenPath).Should().BeNull();
        }
    }
}
