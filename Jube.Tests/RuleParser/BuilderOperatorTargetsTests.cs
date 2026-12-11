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
using Jube.Data.QueryBuilder;
using Jube.Data.QueryBuilder.Models;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class BuilderOperatorTargetsTests
    {
        [Fact]
        public void EveryExtractionOperatorIsACatalogueOperator()
        {
            foreach (var type in Enum.GetValues<BuilderFieldType>())
            {
                foreach (var op in BuilderProfile.ExtractionOperators[type])
                {
                    BuilderOperators.ByType.ContainsKey(op).Should().BeTrue($"C-20 {op} on {type}");
                    BuilderOperators.SupportsExtraction(op, type).Should().BeTrue($"C-20 {op} on {type}");
                }
            }
        }

        [Fact]
        public void NoOperatorIsOfferedForATypeItCannotRenderOrEvaluate()
        {
            foreach (var definition in BuilderOperators.All)
            {
                foreach (var type in definition.ApplyTo)
                {
                    (definition.Template != null && definition.RuleTextTypes.Contains(type) ||
                     definition.Evaluators.ContainsKey(type)).Should().BeTrue($"C-21 {definition.Type} on {type}");
                }
            }
        }

        [Fact]
        public void HasIsOfferedOnListsOnly()
        {
            foreach (var type in Enum.GetValues<BuilderFieldType>())
            {
                BuilderProfile.RuleTextOperators[type].Contains(BuilderProfile.Has).Should()
                    .Be(type == BuilderFieldType.List, $"C-22 {type}");
            }
        }

        [Fact]
        public void AnOperatorThatTakesAFieldIsNeverInMemoryCapable()
        {
            BuilderOperators.All
                .Where(o => o.Arguments.Any(a => a.Kind is BuilderArgumentKind.Field or BuilderArgumentKind.List))
                .Should().OnlyContain(o => !o.InMemoryCapable, "C-23");

            foreach (var type in Enum.GetValues<BuilderFieldType>())
            {
                BuilderProfile.Operators[type].Select(o => BuilderOperators.ByType[o])
                    .All(o => o.InMemoryCapable).Should().BeTrue($"C-23 {type}");
            }
        }
    }
}
