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

using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Parser;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Parser
{
    [Trait("Category", "Unit")]
    public sealed class RuleParseClassNameAuditTests
    {
        [Theory]
        [InlineData(1, "InlineFunction")]
        [InlineData(2, "GatewayRule")]
        [InlineData(3, "GatewayRule")]
        [InlineData(4, "CalculationRule")]
        [InlineData(5, "ActivationRule")]
        [InlineData(0, null)]
        [InlineData(6, null)]
        public void EachRuleTypeIsGivenItsWrapperClassNameAndUnknownTypesNone(int ruleType, string? expected)
        {
            RuleParse.ClassName(ruleType).Should().Be(expected);
        }

        [Theory]
        [InlineData(2, new[] { "log4net.dll", "Jube.Dictionary.dll", "Jube.Svirfd.dll" })]
        [InlineData(5, new[]
        {
            "log4net.dll", "Jube.Dictionary.dll", "Jube.Svirfd.dll", "Jube.HttpAdaptationProtocol.dll",
            "Jube.GraphRecallProtocol.dll"
        })]
        public void TheEngineReferencesAreExactlyTheListedAssembliesForTheRuleType(int ruleType, string[] expected)
        {
            RuleParse.EngineReferences(ruleType).Select(Path.GetFileName).Should().Equal(expected);
        }
    }
}
