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
using Jube.Dto.Invoke;
using Jube.Resources;
using Jube.Validations.Invoke;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class SanctionSearchRequestDtoValidatorTests
    {
        private static readonly SanctionSearchRequestDtoValidator validator = new(
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(InvokeResources)));

        [Fact]
        public void ARequestWithoutTheMatchingOptionsIsValid()
        {
            var result = validator.Validate(new SanctionSearchRequestDto { MultiPartString = "Ivan Petrov" });

            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("1", "0", "true")]
        [InlineData("2", "0.85", "false")]
        [InlineData("3", "1", "True")]
        [InlineData("", "", "")]
        public void TheMatchingOptionsOfASanctionCheckAreValid(string algorithm, string similarity,
            string transliterate)
        {
            var result = validator.Validate(new SanctionSearchRequestDto
            {
                MultiPartString = "Ivan Petrov", MatchAlgorithmId = algorithm, MinimumSimilarity = similarity,
                Transliterate = transliterate
            });

            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("0")]
        [InlineData("4")]
        [InlineData("257")]
        [InlineData("-1")]
        [InlineData("1.5")]
        [InlineData("TokenSet")]
        public void AnUndefinedMatchAlgorithmIsRefused(string algorithm)
        {
            var result = validator.Validate(new SanctionSearchRequestDto
            {
                MultiPartString = "Ivan Petrov", MatchAlgorithmId = algorithm
            });

            result.Errors.Should().ContainSingle(c => c.PropertyName == "MatchAlgorithmId");
        }

        [Theory]
        [InlineData("-0.1")]
        [InlineData("1.01")]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        [InlineData("high")]
        public void AMinimumSimilarityOutsideZeroToOneIsRefused(string similarity)
        {
            var result = validator.Validate(new SanctionSearchRequestDto
            {
                MultiPartString = "Ivan Petrov", MinimumSimilarity = similarity
            });

            result.Errors.Should().ContainSingle(c => c.PropertyName == "MinimumSimilarity");
        }

        [Theory]
        [InlineData("1")]
        [InlineData("yes")]
        public void ATransliterateThatIsNotTrueOrFalseIsRefused(string transliterate)
        {
            var result = validator.Validate(new SanctionSearchRequestDto
            {
                MultiPartString = "Ivan Petrov", Transliterate = transliterate
            });

            result.Errors.Should().ContainSingle(c => c.PropertyName == "Transliterate");
        }
    }
}
