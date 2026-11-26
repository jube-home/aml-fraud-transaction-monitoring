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
    public class AskJoobyConversationSearchListDto
    {
        [Description("True when the caller is a landlord and so sees every tenant.")]
        [Key(0)]
        public bool Landlord { get; set; }

        [Description("True when older conversations exist beyond this page.")]
        [Key(1)]
        public bool HasMore { get; set; }

        [Description("The cursor to pass to get the next page, or null when there is no more.")]
        [Key(2)]
        public int? NextAfterId { get; set; }

        [Description("The conversations on this page, newest first.")]
        [Key(3)]
        public List<AskJoobyConversationSearchRowDto> Rows { get; set; } = [];
    }
}