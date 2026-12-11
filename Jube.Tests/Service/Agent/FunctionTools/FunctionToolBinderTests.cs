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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents;
using Jube.AskJooby.Agents.Basic;
using Jube.Service.Agent.FunctionTools;
using Microsoft.Extensions.AI;
using Xunit;
using Xunit.Abstractions;

namespace Jube.Test.Service.Agent.FunctionTools
{
    [Trait("Category", "Unit")]
    public sealed class FunctionToolBinderTests(ITestOutputHelper output)
    {
        private const int MaximumSupervisorSchemaCharacters = 24000;

        private static AIFunction Function(string name, TimeProvider? timeProvider = null)
        {
            return FunctionToolBinder.Bind([name], timeProvider: timeProvider).Single().Function;
        }

        private static async Task<string> InvokeAsync(string name, params (string Name, object Value)[] arguments)
        {
            var result = await Function(name).InvokeAsync(
                new AIFunctionArguments(arguments.ToDictionary(a => a.Name, object? (a) => a.Value)));

            return result?.ToString() ?? string.Empty;
        }

        [Fact]
        public void EveryAgentBindsExactlyItsOwnNamesWithARealPermission()
        {
            foreach (var (agentType, toolNames) in FunctionToolAgentToolNames.All)
            {
                var bound = FunctionToolBinder.Bind(toolNames);

                bound.Select(t => t.Function.Name).Should().BeEquivalentTo(toolNames, agentType);
                bound.Should().OnlyContain(t => t.RequiredPermissions.Count > 0
                                                && t.RequiredPermissions.SequenceEqual(FunctionToolPermissions.Required)
                                                && !t.RequiresSnapshot && !t.RequiresLandlord);
            }
        }

        [Fact]
        public void AnExcludedToolIsNeverBoundEvenWhenNamed()
        {
            FunctionToolBinder.Bind(["HmacText"]).Should().BeEmpty();
        }

        [Fact]
        public async Task ABoundCallReturnsTheRealAnswerAsync()
        {
            (await InvokeAsync("IsLeapYear", ("year", 2028))).Should().BeEquivalentTo("true");
            (await InvokeAsync("ValidateIban", ("iban", "GB29NWBK60161331926819"))).Should().Contain("NWBK");

            var speed = await InvokeAsync("ImpliedTravelSpeed", ("latitude1", 51.5074), ("longitude1", -0.1278),
                ("latitude2", 1.3521), ("longitude2", 103.8198), ("hoursElapsed", 2.0));

            double.Parse(speed, System.Globalization.CultureInfo.InvariantCulture).Should().BeInRange(5000, 6000);
        }

        [Fact]
        public async Task TheClockIsReadThroughTheSuppliedTimeProviderAsync()
        {
            var instant = new DateTimeOffset(2026, 8, 17, 14, 5, 0, TimeSpan.Zero);

            var result = await Function("CurrentUtcTime", new FixedTimeProvider(instant))
                .InvokeAsync(new AIFunctionArguments());

            result!.ToString().Should().Contain("2026-08-17T14:05:00");
        }

        [Fact]
        public async Task ARefusalReachesTheModelAsWordsAsync()
        {
            var result = await InvokeAsync("CurrencyMinorUnitDigits", ("currencyCode", "ZZZ"));

            result.Should().Contain("ZZZ");
        }

        [Fact]
        public Task AnyOtherFailureStillThrowsAsync()
        {
            var inner = AIFunctionFactory.Create(string () => throw new InvalidOperationException("broken"), "Broken");
            var wrapped = new FunctionToolBoundAiFunction(inner);

            var act = () => wrapped.InvokeAsync(new AIFunctionArguments()).AsTask();

            return act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public void EveryBoundToolResolvesToAnIconOfItsOwnGroup()
        {
            var bound = FunctionToolBinder.Bind([.. FunctionToolAgentToolNames.All.SelectMany(p => p.Value)]);

            bound.Select(t => t.Function.Name).Where(name => AgentToolIcons.Resolve(name) == AgentToolIcons.Default)
                .Should().BeEmpty();
        }

        [Fact]
        public void NoSupervisorCarriesMoreSchemaThanTheBudget()
        {
            var sizes = new Dictionary<string, int>();

            foreach (var supervisor in AgentDefinitions.All["calculation-desk"].AllowedDelegates!
                         .Where(d => d.StartsWith("calculation-desk.", StringComparison.Ordinal)))
            {
                var names = AgentDefinitions.All[supervisor].AllowedDelegates!
                    .Where(FunctionToolAgentToolNames.All.ContainsKey)
                    .SelectMany(leaf => FunctionToolAgentToolNames.All[leaf])
                    .ToList();

                sizes[supervisor] = FunctionToolBinder.Bind(names).Sum(t =>
                    t.Function.Name.Length + t.Function.Description.Length + t.Function.JsonSchema.GetRawText().Length);

                output.WriteLine($"{supervisor}: {names.Count} tools, {sizes[supervisor]} characters");
            }

            sizes.Should().HaveCount(6);
            sizes.Values.Should().OnlyContain(size => size < MaximumSupervisorSchemaCharacters);
        }
    }
}
