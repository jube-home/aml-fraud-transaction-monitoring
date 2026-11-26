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

namespace Jube.Dto.Repository.CaseNote
{
    [MessagePackObject]
    public class CaseNoteNarrativeRefreshStateDto
    {
        [Description("True when Ask Jooby is configured on this node and a narrative user is set, so a refresh " +
                     "can be queued.")]
        [Key(0)]
        public bool Available { get; set; }

        [Description("True when the request was queued; false when it was refused, with the reason in Outcome.")]
        [Key(1)]
        public bool Queued { get; set; }

        [Description("Why a request was not queued: unavailable, fixed, not_eligible or busy. Empty when queued.")]
        [Key(2)]
        public string Outcome { get; set; } = string.Empty;
    }
}
