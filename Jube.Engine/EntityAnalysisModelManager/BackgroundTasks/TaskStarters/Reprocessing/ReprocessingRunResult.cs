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

// ReSharper disable NotAccessedPositionalProperty.Global

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing
{
    using System;
    using Jube.Dto.Options;

    public enum ReprocessingRunOutcome
    {
        Completed,
        Stopped,
        Failed
    }

    public sealed record ReprocessingRunResult(
        int EntityAnalysisModelsReprocessingRuleInstanceId,
        ReprocessingRunOutcome Outcome,
        long Processed,
        long Sampled,
        long Matched,
        long Errors,
        int Pages,
        string Failure,
        long Rewritten = 0,
        long Unchanged = 0,
        long NoGatewayMatch = 0,
        long PartialHistory = 0,
        ReprocessingFailureCategory? FailureCategory = null);

    public sealed record ReprocessingPageTiming(int Page, int Documents, TimeSpan Fetch, TimeSpan Process);
}