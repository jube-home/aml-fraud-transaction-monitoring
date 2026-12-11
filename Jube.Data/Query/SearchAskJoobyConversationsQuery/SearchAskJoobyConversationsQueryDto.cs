/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.SearchAskJoobyConversationsQuery
{
    public sealed class SearchAskJoobyConversationsQueryDto
    {
        public int Id { get; set; }
        public Guid? Guid { get; set; }
        public int? TenantRegistryId { get; set; }
        public string TenantName { get; set; }
        public string Title { get; set; }
        public string CreatedUser { get; set; }
        public byte? OriginId { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ActivityDate { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedDate { get; set; }
        public string DeletedUser { get; set; }
        public int Messages { get; set; }
        public int Turns { get; set; }
        public bool Flagged { get; set; }
        public bool GuardRejected { get; set; }
        public string Excerpt { get; set; }
        public int? CaseId { get; set; }
        public long? ProcessInstanceId { get; set; }

        public short? HealthLevelId { get; set; }

        public short? HealthEffortId { get; set; }

        public int HealthFlags { get; set; }

        public int LiveTurns { get; set; }

        public long InputTokens { get; set; }

        public long OutputTokens { get; set; }

        public long CachedInputTokens { get; set; }
    }
}