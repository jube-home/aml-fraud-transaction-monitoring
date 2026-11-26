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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.AskJoobyConversationSearch
{
    [MessagePackObject]
    public class AskJoobyConversationSearchRequestDto
    {
        [Description("Words to find in the title or in anything said; every conversation when omitted.")]
        [Key(0)]
        public string? Text { get; set; }

        [Description("Only conversations of this user name.")]
        [Key(1)]
        public string? User { get; set; }

        [Description("Only conversations started this way, by origin name; every origin when omitted.")]
        [Key(2)]
        public string? Origin { get; set; }

        [Description("Start of the period (UTC), by when the conversation was last active.")]
        [Key(3)]
        public DateTime? From { get; set; }

        [Description("End of the period (UTC).")]
        [Key(4)]
        public DateTime? To { get; set; }

        [Description("Active, Deleted or Both; Active when omitted.")]
        [Key(5)]
        public string? State { get; set; }

        [Description("Numeric identifier of the tenant to search; honoured for a landlord only, the caller's own tenant otherwise.")]
        [Key(6)]
        public int? TenantRegistryId { get; set; }

        [Description("True to return only conversations with an answer marked as not what was asked.")]
        [Key(7)]
        public bool Flagged { get; set; }

        [Description("True to return only conversations in which a guard refused something.")]
        [Key(8)]
        public bool GuardRejected { get; set; }

        [Description("Cursor: the identifier of the last conversation of the previous page; the first page when omitted.")]
        [Key(9)]
        public int? AfterId { get; set; }

        [Description("Conversations per page; clamped to the service maximum.")]
        [Key(10)]
        public int? PageSize { get; set; }
    }
}
