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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.GetCaseNoteByCaseKeyValueQuery
{
    public class GetCaseNoteByCaseKeyValueQueryDto
    {
        public int Id { get; set; }
        public int CaseId { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CreatedUser { get; set; }
        public string Note { get; set; }
        public int ActionId { get; set; }
        public string Action { get; set; }
        public int PriorityId { get; set; }
        public string Priority { get; set; }
        public int SourceId { get; set; }
        public int KindId { get; set; }
        public bool IsFinding { get; set; }
        public int Version { get; set; }
        public int? SupersedesNoteId { get; set; }
        public int? AskJoobyConversationId { get; set; }
        public string FixedUser { get; set; }
        public DateTime? FixedDate { get; set; }
    }
}