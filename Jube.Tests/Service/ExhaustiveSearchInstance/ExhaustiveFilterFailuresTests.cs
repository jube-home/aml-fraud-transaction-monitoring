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

using System.Linq;
using FluentAssertions;
using FluentValidation.Results;
using Jube.Service.Repository.ExhaustiveSearchInstance;
using Xunit;

namespace Jube.Test.Service.ExhaustiveSearchInstance
{
    [Trait("Category", "Unit")]
    public sealed class ExhaustiveFilterFailuresTests
    {
        private static ValidationFailure Failure(string property, string code, string message = "required")
        {
            return new ValidationFailure(property, message) { ErrorCode = code };
        }

        [Fact]
        public void TheDerivedRequiredFailures_CollapseOntoTheFilterRules()
        {
            var results = new ValidationResult(
            [
                Failure("FilterJson", "FilterJsonNotEmpty"),
                Failure("FilterSql", "FilterSqlNotEmpty"),
                Failure("FilterTokens", "FilterTokensNotEmpty")
            ]);

            ExhaustiveFilterFailures.Fold(results);

            results.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("FilterJsonNotEmpty");
        }

        [Fact]
        public void AFailureOnADerivedProperty_IsReportedUnderTheFilterRulesAndKeepsItsCode()
        {
            var results = new ValidationResult([Failure("FilterSql", "FilterSqlSchema", "no such column")]);

            ExhaustiveFilterFailures.Fold(results);

            var failure = results.Errors.Should().ContainSingle().Subject;
            failure.PropertyName.Should().Be("FilterJson");
            failure.ErrorCode.Should().Be("FilterSqlSchema");
        }

        [Fact]
        public void RepeatedMessages_AreReportedOnceAndOtherFailuresAreLeftAlone()
        {
            var results = new ValidationResult(
            [
                Failure("Name", "NameNotEmpty"),
                Failure("FilterSql", "FilterSqlNotEmpty"),
                Failure("FilterTokens", "FilterTokensNotEmpty")
            ]);

            ExhaustiveFilterFailures.Fold(results);

            results.Errors.Select(e => e.PropertyName).Should().Equal("Name", "FilterJson");
        }
    }
}
