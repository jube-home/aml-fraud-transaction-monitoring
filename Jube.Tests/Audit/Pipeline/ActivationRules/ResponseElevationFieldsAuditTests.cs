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

namespace Jube.Test.Audit.Pipeline.ActivationRules
{
    [Trait("Category", "Unit")]
    public sealed class ResponseElevationFieldsAuditTests
    {
        private static EntityAnalysisModelActivationRule Rule(int elevation, string tag, bool enabled = true)
        {
            var rule = AuditContextBuilder.Rule("Rule" + tag, true);
            rule.EnableResponseElevation = enabled;
            rule.ResponseElevation = elevation;
            rule.ResponseElevationContent = "C" + tag;
            rule.ResponseElevationRedirect = "https://" + tag + ".test";
            rule.ResponseElevationForeColor = "#fore" + tag;
            rule.ResponseElevationBackColor = "#back" + tag;

            return rule;
        }

        [Fact]
        public void TheFiveFieldsAlwaysComeFromTheRuleThatLastRaisedOrMatchedTheHighWaterMark()
        {
            var context = AuditContextBuilder.Create();
            context.EntityAnalysisModel.Counters.MaxResponseElevation = 10;
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit = 10;
            var elevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;
            var highWaterMark = 0d;

            context.ProcessResponseElevation(Rule(5, "A"), ref highWaterMark, false);

            using (new AssertionScope())
            {
                elevation.Value.Should().Be(5);
                elevation.Content.Should().Be("CA");
                elevation.Redirect.Should().Be("https://A.test");
                elevation.ForeColor.Should().Be("#foreA");
                elevation.BackColor.Should().Be("#backA");
            }

            context.ProcessResponseElevation(Rule(7, "B"), ref highWaterMark, false);

            using (new AssertionScope())
            {
                elevation.Value.Should().Be(7);
                elevation.Content.Should().Be("CB");
                elevation.Redirect.Should().Be("https://B.test");
                elevation.ForeColor.Should().Be("#foreB");
                elevation.BackColor.Should().Be("#backB");
            }

            context.ProcessResponseElevation(Rule(3, "C"), ref highWaterMark, false);
            context.ProcessResponseElevation(Rule(9, "D", false), ref highWaterMark, false);
            context.ProcessResponseElevation(Rule(9, "F"), ref highWaterMark, true);

            using (new AssertionScope())
            {
                elevation.Value.Should().Be(7);
                elevation.Content.Should().Be("CB");
                elevation.BackColor.Should().Be("#backB");
                highWaterMark.Should().Be(7);
            }

            context.ProcessResponseElevation(Rule(7, "E"), ref highWaterMark, false);

            using var scope = new AssertionScope();
            elevation.Value.Should().Be(7);
            elevation.Content.Should().Be("CE");
            elevation.Redirect.Should().Be("https://E.test");
        }
    }
}
