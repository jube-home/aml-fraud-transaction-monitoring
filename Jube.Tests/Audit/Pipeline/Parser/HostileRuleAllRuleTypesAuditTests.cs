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
using Jube.Parser;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Jube.Test.RuleParser;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Parser
{
    [Trait("Category", "Unit")]
    public sealed class HostileRuleAllRuleTypesAuditTests
    {
        [Theory]
        [MemberData(nameof(HostileRuleSeeds.AllRuleTypes), MemberType = typeof(HostileRuleSeeds))]
        public void AHostileRuleNeverCompilesAsAnAbstractionRuleACalculationOrAnInlineFunction(int ruleType,
            string spelling, string ruleText)
        {
            var result = RuleParse.Execute(ruleText, ruleType, RuleParseTests.Environment(), TestLog.NoOp,
                RuleParse.DefaultReferences());

            result.Compiled.Should()
                .BeFalse($"'{spelling}' of a hostile rule must not compile as rule type {ruleType}");
            result.ClassName.Should().BeNull();
        }
    }
}