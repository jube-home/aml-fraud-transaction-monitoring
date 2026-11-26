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

namespace Jube.Dto.Repository.CaseLink
{
    [Description("A request to link two cases, or to remove the link between them.")]
    [MessagePackObject]
    public class CaseLinkRequestDto
    {
        [Description("Identifier of the case being viewed. Required.")]
        [Key(0)]
        public int CaseId { get; set; }

        [Description("Identifier of the case to link it to, or to unlink it from. Required, and not the same case.")]
        [Key(1)]
        public int OtherCaseId { get; set; }

        [Description("Optional free text on why the cases are related, at most 500 characters.")]
        [Key(2)]
        public string? Reason { get; set; }
    }
}
