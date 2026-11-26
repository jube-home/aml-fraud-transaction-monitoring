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
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.SearchProcessInstancesQuery.Models
{
    using System;
    using System.Collections.Generic;

    public class SearchProcessInstancesFilter
    {
        public IReadOnlyCollection<int> DefinitionVersionIds { get; set; }
        public bool? Running { get; set; }
        public string DefinitionKey { get; set; }
        public string BusinessKey { get; set; }
        public string CaseKeyValue { get; set; }
        public int MaximumCaseKeyMatches { get; set; }
        public string StartedUser { get; set; }
        public SearchProcessInstancesWaitingOn WaitingOn { get; set; }
        public string WaitingOnName { get; set; }
        public string StepKey { get; set; }
        public bool? Overdue { get; set; }
        public bool? HasIncident { get; set; }
        public DateTime? StartedFrom { get; set; }
        public DateTime? StartedBefore { get; set; }
        public DateTime? EndedFrom { get; set; }
        public DateTime? EndedBefore { get; set; }
        public SearchProcessInstancesSort Sort { get; set; }
        public DateTime NoDueDate { get; set; }
        public bool Ascending { get; set; }
        public DateTime? CursorValue { get; set; }
        public long? CursorId { get; set; }
        public int Limit { get; set; }
    }
}
