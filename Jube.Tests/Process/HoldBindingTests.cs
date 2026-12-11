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
using Jube.Data.Poco;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Repository.CaseDecisionRequest;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class HoldBindingTests
    {
        private static ProcessBinding Row(string key, int approvers, bool enabled = true)
        {
            return new ProcessBinding
            {
                DefinitionKey = key, RequiredApprovers = approvers, Enabled = enabled, ModeId = 2
            };
        }

        [Fact]
        public void TheOnlyEnabledBindingIsUsed()
        {
            var hook = Row("hook", 1);
            var workflow = Row("workflow", 1);

            HoldBinding.Choose(hook, null).Should().BeSameAs(hook);
            HoldBinding.Choose(null, workflow).Should().BeSameAs(workflow);
            HoldBinding.Choose(Row("hook", 3, false), workflow).Should().BeSameAs(workflow);
            HoldBinding.Choose(null, null).Should().BeNull();
            HoldBinding.Choose(Row("hook", 1, false), Row("workflow", 1, false)).Should().BeNull();
        }

        [Theory]
        [InlineData(1, 3, 3)]
        [InlineData(4, 2, 4)]
        public void WhenBothAreEnabledTheReleaseHookProcessRunsWithTheHigherNumberOfPeople(int onHook,
            int onWorkflow, int expected)
        {
            var hook = Row("hook", onHook);

            var chosen = HoldBinding.Choose(hook, Row("workflow", onWorkflow))!;

            chosen.DefinitionKey.Should().Be("hook");
            chosen.RequiredApprovers.Should().Be(expected);
            hook.RequiredApprovers.Should().Be(onHook);
        }

        [Fact]
        public void AReleaseHookTakesOnlyTheDecisionsToReleaseAndToRefuse()
        {
            ProcessBindingCatalogue.IsDeclared(ProcessBindingEntityKind.ReleaseHook).Should().BeTrue();
            ProcessBindingCatalogue.DefaultDecision(ProcessBindingEntityKind.ReleaseHook).Should().Be(4);

            for (var decision = 0; decision < 10; decision++)
            {
                ProcessBindingCatalogue.Allows(ProcessBindingEntityKind.ReleaseHook, decision)
                    .Should().Be(decision is 4 or 5);
            }
        }
    }
}
