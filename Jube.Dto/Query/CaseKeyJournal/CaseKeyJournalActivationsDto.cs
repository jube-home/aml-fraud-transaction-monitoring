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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("Every rule and model that fired across the transactions of a journal view.")]
    [MessagePackObject]
    public class CaseKeyJournalActivationsDto
    {
        [Description(
            "The scope the cards were drawn from: the key, the workflow, the window and how many transactions were read.")]
        [Key(0)]
        public CaseKeyJournalActivationsMetaDto Meta { get; set; } = new();

        [Description("One card per rule or model that fired on a transaction of the view. Empty when nothing fired.")]
        [Key(1)]
        public List<CaseKeyJournalActivationCardDto> Cards { get; set; } = [];
    }
}