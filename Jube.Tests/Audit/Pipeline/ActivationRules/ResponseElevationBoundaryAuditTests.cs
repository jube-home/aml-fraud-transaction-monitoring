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

using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Pipeline.Support;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Pipeline.ActivationRules
{
    [Trait("Category", "Unit")]
    public sealed class ResponseElevationBoundaryAuditTests
    {
        private static Context LimitedContext()
        {
            var context = AuditContextBuilder.Create();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 10;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 6;

            return context;
        }

        private static EntityAnalysisModelActivationRule Rule(double elevation, string content = "C",
            string redirect = "R")
        {
            var rule = AuditContextBuilder.Rule("E" + elevation, true);
            rule.EnableResponseElevation = true;
            rule.ResponseElevation = (int)elevation;
            rule.ResponseElevationContent = content;
            rule.ResponseElevationRedirect = redirect;
            rule.ResponseElevationForeColor = "#111111";
            rule.ResponseElevationBackColor = "#222222";

            return rule;
        }

        [Theory]
        [InlineData(6, 6, 0, 0)]
        [InlineData(7, 6, 1, 0)]
        [InlineData(10, 6, 1, 0)]
        [InlineData(11, 10, 0, 1)]
        public void TheGatewayLimitAndTheModelMaximumCapTheElevationAndCountTheirOwnBreach(double elevation,
            double expectedValue, int expectedGatewayLimitBreaches, int expectedModelMaximumBreaches)
        {
            var context = LimitedContext();
            var highWaterMark = 0d;

            context.ProcessResponseElevation(Rule(elevation), ref highWaterMark, false);

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value.Should().Be(expectedValue);
            context.EntityAnalysisModel.Counters.ResponseElevationValueGatewayLimitCounter.Should()
                .Be(expectedGatewayLimitBreaches);
            context.EntityAnalysisModel.Counters.ResponseElevationFrequencyLimitCounter.Should().Be(0);
            context.EntityAnalysisModel.Counters.ResponseElevationValueLimitCounter.Should()
                .Be(expectedModelMaximumBreaches);
        }

        [Fact]
        public void ALowerElevationAfterAHigherOneChangesNothingNotEvenTheContentOrRedirect()
        {
            var context = LimitedContext();
            var highWaterMark = 0d;

            context.ProcessResponseElevation(Rule(7, "first", "https://first.test"), ref highWaterMark, false);
            context.ProcessResponseElevation(Rule(5, "second", "https://second.test"), ref highWaterMark, false);

            using var scope = new AssertionScope();
            var elevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;
            elevation.Value.Should().Be(6);
            elevation.Content.Should().Be("first");
            elevation.Redirect.Should().Be("https://first.test");
            highWaterMark.Should().Be(7);
        }
    }
}