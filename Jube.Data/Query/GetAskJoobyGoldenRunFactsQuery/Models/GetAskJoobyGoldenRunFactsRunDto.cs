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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace Jube.Data.Query.GetAskJoobyGoldenRunFactsQuery.Models
{
    public class GetAskJoobyGoldenRunFactsRunDto
    {
        public int Id { get; set; }

        public int? ParentAskJoobyRunId { get; set; }

        public string? AgentType { get; set; }

        public byte? StopReasonId { get; set; }

        public byte? HealthLevelId { get; set; }

        public byte? HealthEffortId { get; set; }

        public byte? PeakHealthLevelId { get; set; }

        public byte? PeakHealthEffortId { get; set; }

        public string? SettingsStamp { get; set; }
    }
}
