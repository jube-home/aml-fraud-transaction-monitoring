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
    [Description("The payload of an archived transaction, limited to the fields the caller's roles may see on " +
                 "the Case Workflow. Every read is audited. Read-only.")]
    [MessagePackObject]
    public class CaseKeyJournalPayloadDto
    {
        [Description("The archive id of the transaction.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("Guid the engine gave the transaction when it was processed.")]
        [Key(1)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Description("The payload fields the caller's roles may see, by name.")]
        [Key(2)]
        public Dictionary<string, object?> Fields { get; set; } = [];
    }
}