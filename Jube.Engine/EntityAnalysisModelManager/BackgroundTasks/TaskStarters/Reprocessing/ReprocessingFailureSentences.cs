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

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing
{
    using System;
    using Jube.Dto.Options;

    public static class ReprocessingFailureSentences
    {
        public const string Unexpected = "The reprocessing run stopped on an unexpected error. See the engine log.";
        public const string RuleNotLoaded = "The reprocessing rule could not be loaded.";
        public const string RuleEmptyOrUnparsed = "The reprocessing rule is empty or does not parse.";
        public const string RuleNotCompiled = "The reprocessing rule does not compile.";
        public const string RuleHasNoMatch = "The compiled reprocessing rule does not expose a Match function.";
        public const string IntervalNotValid = "The reprocessing interval is not valid.";

        public static string For(ReprocessingFailureCategory category)
        {
            return category switch
            {
                ReprocessingFailureCategory.Unexpected => Unexpected,
                ReprocessingFailureCategory.RuleNotLoaded => RuleNotLoaded,
                ReprocessingFailureCategory.RuleEmptyOrUnparsed => RuleEmptyOrUnparsed,
                ReprocessingFailureCategory.RuleNotCompiled => RuleNotCompiled,
                ReprocessingFailureCategory.RuleHasNoMatch => RuleHasNoMatch,
                ReprocessingFailureCategory.IntervalNotValid => IntervalNotValid,
                _ => throw new ArgumentOutOfRangeException(nameof(category), category, null)
            };
        }
    }
}
