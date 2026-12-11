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
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelManager.Reprocessing
{
    [Trait("Category", "Unit")]
    public sealed class ReprocessingFailureSentencesTests
    {
        [Fact]
        public void TheCategoriesAreNumberedOneToSix()
        {
            Enum.GetValues<ReprocessingFailureCategory>().Select(c => (int)c).Should().Equal(1, 2, 3, 4, 5, 6);
        }

        [Fact]
        public void EveryCategoryHasItsOwnSentenceThatNamesNoInternals()
        {
            var sentences = Enum.GetValues<ReprocessingFailureCategory>().Select(ReprocessingFailureSentences.For)
                .ToList();

            sentences.Should().OnlyHaveUniqueItems();
            sentences.Should().OnlyContain(s => !string.IsNullOrWhiteSpace(s));

            foreach (var sentence in sentences)
            {
                sentence.Should().NotContain("Exception").And.NotContain("Npgsql").And.NotContain("SQL");
            }
        }
    }
}
