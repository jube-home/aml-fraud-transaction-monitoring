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
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.HttpAdaptationProtocol;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Pipeline.ContextExtensions
{
    [Trait("Category", "Unit")]
    public sealed class AdaptationInputExtractionAuditTests
    {
        private static Context ContextWithValues()
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload
            {
                Payload = new DictionaryNoBoxing<string>(),
                Dictionary = new PooledDictionary<string, double> { ["V"] = 1.5 },
                TtlCounter = new PooledDictionary<string, double> { ["V"] = 1.5 },
                Sanction = new PooledDictionary<string, double> { ["V"] = 1.5 },
                AbstractionCalculation = new PooledDictionary<string, double> { ["V"] = 1.5 },
                Abstraction = new PooledDictionary<string, double> { ["V"] = 1.5 }
            };
            payload.Payload.Add("V", 1.5);
            payload.Payload.Add("I", 7);
            payload.Payload.Add("T", "abc");

            return new Context { EntityAnalysisModelInstanceEntryPayload = payload };
        }

        [Theory]
        [InlineData("Svirfd.Risk.Score", "Risk.Score")]
        [InlineData("Abstraction.Velocity", "Velocity")]
        [InlineData("Plain", "Plain")]
        public void CleanNameStripsTheNamespaceAndKeepsTheRestOfASvirfdPath(string name, string expected)
        {
            AdaptationInputExtraction.CleanName(name).Should().Be(expected);
        }

        [Theory]
        [InlineData(7, "AbstractionCalculation.Ratio", 6)]
        [InlineData(7, "Other", 7)]
        [InlineData(7, null, 7)]
        [InlineData(3, "AbstractionCalculation.Ratio", 3)]
        public void OnlyAProcessingTypeOfSevenNamingACalculationIsRemappedToSix(int type, string? name, int expected)
        {
            AdaptationInputExtraction.EffectiveProcessingTypeId(type, name!).Should().Be(expected);
        }

        [Theory]
        [InlineData(1, 1.5)]
        [InlineData(2, 1.5)]
        [InlineData(3, 1.5)]
        [InlineData(4, 1.5)]
        [InlineData(6, 1.5)]
        [InlineData(5, 1.5)]
        [InlineData(0, 1.5)]
        public void ANumberIsReadFromTheSourceTheProcessingTypeNamesAndAMissingNameIsNotFound(int type,
            double expected)
        {
            var context = ContextWithValues();

            AdaptationInputExtraction.TryGetValue(context, type, "V", out var value).Should().BeTrue();
            value.Should().Be(expected);
            AdaptationInputExtraction.TryGetValue(context, type, "Missing", out _).Should().BeFalse();
        }

        [Fact]
        public void AnIntegerPayloadFieldIsReadAsItsNumber()
        {
            AdaptationInputExtraction.TryGetValue(ContextWithValues(), 1, "I", out var value).Should().BeTrue();
            value.Should().Be(7);
        }

        [Theory]
        [InlineData(1, ProtocolConstants.Source.Payload)]
        [InlineData(2, ProtocolConstants.Source.Dictionary)]
        [InlineData(3, ProtocolConstants.Source.TtlCounter)]
        [InlineData(4, ProtocolConstants.Source.Sanction)]
        [InlineData(6, ProtocolConstants.Source.AbstractionCalculation)]
        [InlineData(8, ProtocolConstants.Source.Graph)]
        [InlineData(9, ProtocolConstants.Source.Svirfd)]
        [InlineData(5, ProtocolConstants.Source.Abstraction)]
        [InlineData(7, ProtocolConstants.Source.Abstraction)]
        [InlineData(0, ProtocolConstants.Source.Abstraction)]
        public void EachProcessingTypeMapsToItsProtocolSourceAndTheRestToAbstraction(int type, string expected)
        {
            AdaptationInputExtraction.ProtocolSource(type).Should().Be(expected);
        }

        [Fact]
        public void TextIsInvariantUnderAGermanCultureAndAnAbsentValueIsNotFound()
        {
            var previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            try
            {
                var context = ContextWithValues();
                using var scope = new AssertionScope();
                AdaptationInputExtraction.TryGetText(context, 1, "T", out var text).Should().BeTrue();
                text.Should().Be("abc");
                AdaptationInputExtraction.TryGetText(context, 2, "V", out var number).Should().BeTrue();
                number.Should().Be("1.5");
                AdaptationInputExtraction.TryGetText(context, 3, "Missing", out var missing).Should().BeFalse();
                missing.Should().BeNull();
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
