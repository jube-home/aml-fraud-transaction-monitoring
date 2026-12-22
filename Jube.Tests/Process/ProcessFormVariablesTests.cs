/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessFormVariablesTests
    {
        [Fact]
        public void TheDeclarationIsReadAsVariableEqualsFieldPairsSeparatedByBars()
        {
            var parsed = ProcessFormVariables.Parse(" risk = RiskScore | note=Note |x=Y");

            parsed.Select(p => (p.Variable, p.Field)).Should()
                .Equal(("risk", "RiskScore"), ("note", "Note"), ("x", "Y"));
        }

        [Fact]
        public void BadNamesDuplicatesAndPairsWithoutAnEqualsSignAreIgnored()
        {
            var parsed = ProcessFormVariables.Parse("a=A|a=B|1bad=C|jubeX=D|has space=E|noequals|=F|g=");

            parsed.Select(p => p.Variable).Should().Equal("a");
        }

        [Fact]
        public void AtMostTwentyVariablesAreKept()
        {
            var declared = string.Join("|", Enumerable.Range(0, 30).Select(i => $"v{i}=F{i}"));

            ProcessFormVariables.Parse(declared).Should().HaveCount(20);
            ProcessFormVariables.Parse(null).Should().BeEmpty();
            ProcessFormVariables.Parse("  ").Should().BeEmpty();
        }

        [Fact]
        public void SubmittedValuesBecomeTextNumberOrBooleanVariablesAndUnknownFieldsAreSkipped()
        {
            var mappings = ProcessFormVariables.Parse("t=T|i=I|d=D|b=B|j=J|n=N|gone=Gone");

            var collected = ProcessFormVariables.Collect(mappings, new Dictionary<string, object?>
            {
                ["T"] = "text",
                ["I"] = 7,
                ["D"] = 2.5,
                ["B"] = true,
                ["J"] = new JValue(9L),
                ["N"] = null
            }, Infrastructure.TestLog.NoOp);

            collected["t"].Should().Be(ProcessVariable.Text("text"));
            collected["i"].Should().Be(ProcessVariable.Integer(7));
            collected["d"].Should().Be(ProcessVariable.Decimal(2.5));
            collected["b"].Should().Be(ProcessVariable.Boolean(true));
            collected["j"].Should().Be(ProcessVariable.Integer(9));
            collected.Should().NotContainKeys("n", "gone");
        }

        [Fact]
        public void TheDeclarationOnAUserTaskReachesItsPolicy()
        {
            const string diagram = "<bpmn:definitions xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" " +
                                   "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\"><bpmn:process id=\"p\">" +
                                   "<bpmn:userTask id=\"u\"><bpmn:extensionElements><camunda:properties>" +
                                   "<camunda:property name=\"jube.formVariables\" value=\"a=A\"/>" +
                                   "</camunda:properties></bpmn:extensionElements></bpmn:userTask></bpmn:process></bpmn:definitions>";

            ProcessTaskPolicies.Parse(diagram)["u"].FormVariables.Should().ContainSingle()
                .Which.Should().Be(new FormVariableMapping("a", "A"));
        }
    }
}