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
using System.Threading;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Extensions;
using Jube.HttpAdaptationProtocol;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Models
{
    [Trait("Category", "Unit")]
    public sealed class ReplaceTokensAuditTests
    {
        private static EntityAnalysisModelInstanceEntryPayload NewPayload()
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload
            {
                Payload = new DictionaryNoBoxing<string>(),
                Abstraction = new PooledDictionary<string, double>(),
                Dictionary = new PooledDictionary<string, double>(),
                TtlCounter = new PooledDictionary<string, double>(),
                Sanction = new PooledDictionary<string, double>(),
                HttpAdaptation = new PooledDictionary<string, Adaptation>(),
                ExhaustiveAdaptation = new PooledDictionary<string, double>(),
                AdvancedAnalyticsAdaptation = new PooledDictionary<string, double>(),
                Activation = new PooledDictionary<string, EntityModelActivationRulePayload>()
            };

            payload.Payload.Add("Name", "Ann");
            payload.Abstraction["A"] = 1.5;
            payload.Dictionary["D"] = 2.5;
            payload.TtlCounter["T"] = 3.5;
            payload.Sanction["S"] = 4.5;
            payload.HttpAdaptation["H"] = new Adaptation { Value = 5.5 };
            payload.ExhaustiveAdaptation["E"] = 6.5;
            payload.AdvancedAnalyticsAdaptation["V"] = 7.5;
            payload.Activation["Hit"] = new EntityModelActivationRulePayload();

            return payload;
        }

        [Fact]
        public void EveryNamespaceIsReplacedWithItsValueIgnoringTheCaseOfTheNamespace()
        {
            var result = NewPayload().ReplaceTokens(
                "[@Payload.Name@]|[@Abstraction.A@]|[@dictionary.D@]|[@TTLCOUNTER.T@]|[@Sanction.S@]|" +
                "[@HttpAdaptation.H@]|[@ExhaustiveAdaptation.E@]|[@AdvancedAnalyticsAdaptation.V@]|" +
                "[@Activation.Hit@]|[@Activation.Miss@]");

            result.Should().Be("Ann|1.5|2.5|3.5|4.5|5.5|6.5|7.5|true|false");
        }

        [Fact]
        public void NumbersAreWrittenWithTheInvariantCultureWhateverTheCurrentCultureIs()
        {
            var original = Thread.CurrentThread.CurrentCulture;

            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

                NewPayload().ReplaceTokens("[@Abstraction.A@] [@HttpAdaptation.H@]").Should().Be("1.5 5.5");
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }
        }

        [Fact]
        public void TheEncodeFunctionIsAppliedToEveryReplacedValueAndOnlyToThose()
        {
            var result = NewPayload().ReplaceTokens("a=[@Payload.Name@] b=[@Activation.Hit@] c=[@Payload.Unknown@]",
                value => value.ToUpperInvariant());

            result.Should().Be("a=ANN b=TRUE c=[@Payload.Unknown@]");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void ANullOrEmptyInputIsReturnedUnchanged(string? input)
        {
            NewPayload().ReplaceTokens(input!).Should().Be(input);
        }

        [Fact]
        public void ATokenWithNoNamespaceSeparatorAndAnUnknownNamespaceAreLeftAlone()
        {
            NewPayload().ReplaceTokens("[@Name@] [@Nowhere.X@]").Should().Be("[@Name@] [@Nowhere.X@]");
        }
    }
}
