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

using System.Collections.Generic;

namespace Jube.Engine.TrainingData.Models
{
    public sealed record ArchiveTrainingRequest(int TenantRegistryId, int EntityAnalysisModelId)
    {
        public string ClassFilterJson { get; init; }
        public int MinimumClassRows { get; init; } = 30;
        public double AnomalyProbability { get; init; } = 0.02;
        public bool IncludePayload { get; init; }
        public IReadOnlyCollection<string> Exclude { get; init; } = [];
        public string ReportConnectionString { get; init; }
    }
}
