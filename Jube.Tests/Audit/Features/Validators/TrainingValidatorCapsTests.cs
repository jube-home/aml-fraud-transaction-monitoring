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
using System.Reflection;
using FluentAssertions;
using Jube.Service.Repository.AdvancedAnalyticsTrainingRun;
using Xunit;

namespace Jube.Test.Audit.Features.Validators
{
    [Trait("Category", "Unit")]
    public sealed class TrainingValidatorCapsTests
    {
        private static IReadOnlyList<Type> Validators()
        {
            return
            [
                .. typeof(AdvancedAnalyticsKMeansClustererTrainingService).Assembly.GetTypes()
                    .Where(t => t.Namespace == "Jube.Service.Repository.AdvancedAnalyticsTrainingRun"
                                && t.Name.EndsWith("TrainingValidator", StringComparison.Ordinal))
                    .OrderBy(t => t.Name, StringComparer.Ordinal)
            ];
        }

        private static int Constant(Type type, string name)
        {
            return (int)type.GetField(name, BindingFlags.Public | BindingFlags.Static)!.GetRawConstantValue()!;
        }

        [Fact]
        public void ThereAreThirtyTwoTrainingValidators()
        {
            Validators().Should().HaveCount(32);
        }

        [Fact]
        public void EveryValidatorCapsTheNameAt256AndTheVariablesAt500()
        {
            foreach (var validator in Validators())
            {
                Constant(validator, "MaxNameLength").Should().Be(256, validator.Name);
                Constant(validator, "MaxVariables").Should().Be(500, validator.Name);
            }
        }

        [Fact]
        public void EveryValidatorCapsTheRowsAtOneMillionExceptTheBalancedKMeansClustererAtTwoThousand()
        {
            foreach (var validator in Validators())
            {
                var expected = validator.Name == "AdvancedAnalyticsBalancedKMeansClustererTrainingValidator"
                    ? 2000
                    : 1_000_000;

                Constant(validator, "MaxRows").Should().Be(expected, validator.Name);
            }
        }

        [Theory]
        [InlineData("AdvancedAnalyticsKMeansClustererTrainingValidator", "MaxClusters", 200)]
        [InlineData("AdvancedAnalyticsGaussianMixtureClustererTrainingValidator", "MaxComponents", 200)]
        [InlineData("AdvancedAnalyticsGaussianMixtureDensityTrainingValidator", "MaxComponents", 50)]
        [InlineData("AdvancedAnalyticsDecisionTreeClassifierTrainingValidator", "MaxDepthLimit", 30)]
        [InlineData("AdvancedAnalyticsDecisionTreeRegressorTrainingValidator", "MaxDepthLimit", 30)]
        public void TheFamilySpecificCapsHoldTheirValues(string validatorName, string constant, int expected)
        {
            var validator = Validators().Single(t => t.Name == validatorName);

            Constant(validator, constant).Should().Be(expected);
        }
    }
}