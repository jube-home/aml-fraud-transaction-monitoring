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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Resources;
using Jube.Service.Repository.AdvancedAnalyticsTrainingRun;
using Jube.Service.Repository.AdvancedAnalyticsTrainingRun.Models;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Audit.Features.Validators
{
    [Trait("Category", "Unit")]
    public sealed class KMeansTrainingValidatorTests
    {
        private static readonly IStringLocalizer localiser =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(AdvancedAnalyticsTrainingResources));

        private static AdvancedAnalyticsKMeansClustererTrainingDto Valid()
        {
            return new AdvancedAnalyticsKMeansClustererTrainingDto
            {
                AskJoobyAnalyticsInstanceId = 7,
                ModelName = "model",
                VariableNames = ["a", "b"],
                ProcessingTypeIds = [1, 99],
                Inputs = [[1, 2], [3, 4], [5, 6], [7, 8]],
                Clusters = 2
            };
        }

        private static string[] Codes(AdvancedAnalyticsKMeansClustererTrainingDto dto, bool visible = true)
        {
            var validator = new AdvancedAnalyticsKMeansClustererTrainingValidator(localiser,
                (_, _) => Task.FromResult(visible));

#pragma warning disable VSTHRD002
            return
            [
                .. validator.ValidateAsync(dto, CancellationToken.None).GetAwaiter().GetResult().Errors
#pragma warning restore VSTHRD002
                    .Select(e => e.ErrorCode).OrderBy(c => c, StringComparer.Ordinal)
            ];
        }

        [Fact]
        public void AValidRequestHasNoErrors()
        {
            Codes(Valid()).Should().BeEmpty();
        }

        [Fact]
        public void AnInstanceTheCallerCannotSeeIsNotFound()
        {
            Codes(Valid(), false).Should().Equal("InstanceNotFound");
        }

        [Fact]
        public void ANonPositiveInstanceIdIsInvalidAndTheVisibilityCheckIsNotMade()
        {
            var dto = Valid();
            dto.AskJoobyAnalyticsInstanceId = 0;

            Codes(dto, false).Should().Equal("InstanceIdInvalid");
        }

        [Fact]
        public void ABlankModelNameIsRejected()
        {
            var dto = Valid();
            dto.ModelName = "";

            Codes(dto).Should().Contain("ModelNameNotEmpty");
        }

        [Fact]
        public void AModelNameOver256CharactersAndACorrelationKeyOver256AreRejected()
        {
            var dto = Valid();
            dto.ModelName = new string('x', 257);
            dto.CorrelationKey = new string('y', 257);

            Codes(dto).Should().Equal("CorrelationKeyMaximumLength", "ModelNameMaximumLength");
        }

        [Fact]
        public void DuplicateAndBlankVariableNamesAreRejected()
        {
            var duplicate = Valid();
            duplicate.VariableNames = ["a", "a"];
            var blank = Valid();
            blank.VariableNames = ["a", " "];

            Codes(duplicate).Should().Contain("VariableNamesNotUnique");
            Codes(blank).Should().Contain("VariableNameBlank");
        }

        [Fact]
        public void ProcessingTypeIdsMustMatchTheVariablesAndBeOneToSevenOr99()
        {
            var mismatch = Valid();
            mismatch.ProcessingTypeIds = [1];
            var invalid = Valid();
            invalid.ProcessingTypeIds = [1, 8];
            var valid = Valid();
            valid.ProcessingTypeIds = [7, 99];

            Codes(mismatch).Should().Contain("ProcessingTypeIdsMismatch");
            Codes(invalid).Should().Contain("ProcessingTypeIdsInvalid");
            Codes(valid).Should().BeEmpty();
        }

        [Fact]
        public void ARowOfTheWrongLengthIsRejected()
        {
            var dto = Valid();
            dto.Inputs = [[1, 2], [3]];

            Codes(dto).Should().Contain("RowLengthMismatch");
        }

        [Theory]
        [InlineData(0, "ClustersInvalid")]
        [InlineData(201, "ClustersInvalid")]
        [InlineData(5, "ClustersAboveRowCount")]
        public void TheClusterCountIsOneToTwoHundredAndNoMoreThanTheRows(int clusters, string expected)
        {
            var dto = Valid();
            dto.Clusters = clusters;

            Codes(dto).Should().Contain(expected);
        }

        [Theory]
        [InlineData(-0.1, 0.2, "ValidationFractionRange")]
        [InlineData(1.0, 0.2, "ValidationFractionRange")]
        [InlineData(0.2, double.NaN, "TestFractionRange")]
        [InlineData(0.5, 0.5, "FractionsTooLarge")]
        public void TheFractionsAreZeroUpToButNotIncludingOneAndTogetherNoMoreThanPointNine(double validation,
            double test, string expected)
        {
            var dto = Valid();
            dto.ValidationFraction = validation;
            dto.TestFraction = test;

            Codes(dto).Should().Contain(expected);
        }

        [Fact]
        public void FractionsSummingToExactlyPointNineAreAccepted()
        {
            var dto = Valid();
            dto.ValidationFraction = 0.45;
            dto.TestFraction = 0.45;

            Codes(dto).Should().BeEmpty();
        }

        [Fact]
        public void ZeroIterationsAndANegativeOrNonFiniteToleranceAreRejected()
        {
            var iterations = Valid();
            iterations.MaximumIterations = 0;
            var negative = Valid();
            negative.Tolerance = -1;
            var infinite = Valid();
            infinite.Tolerance = double.PositiveInfinity;

            Codes(iterations).Should().Contain("IterationsInvalid");
            Codes(negative).Should().Contain("ToleranceInvalid");
            Codes(infinite).Should().Contain("ToleranceInvalid");
        }
    }
}