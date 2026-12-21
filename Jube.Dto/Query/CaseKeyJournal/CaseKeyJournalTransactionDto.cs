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
using Jube.Dto.Hold;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("The archived transaction as the model and the rules saw it, with every model's decision journey " +
                 "and contributions. Read-only.")]
    [MessagePackObject]
    public class CaseKeyJournalTransactionDto
    {
        [Description("The archive id of the transaction.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("Guid the engine gave the transaction when it was processed.")]
        [Key(1)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Description("The transaction's reference date (UTC).")]
        [Key(2)]
        public DateTimeOffset? ReferenceDate { get; set; }

        [Description("When the transaction was stored (UTC).")]
        [Key(3)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("The response elevation the transaction was given.")]
        [Key(4)]
        public double ResponseElevation { get; set; }

        [Description("The name of the response elevation range the elevation fell inside, when it fell inside one.")]
        [Key(5)]
        public string? ResponseElevationName { get; set; }

        [Description("The hold stamped on the transaction when its response elevation range held or declined it: " +
                     "the state, the range, who released or refused it and why, and every message sent about it. " +
                     "Null when nothing was held. Read-only here: a held payment is released or refused from the " +
                     "case.")]
        [Key(6)]
        public ResponseHold? Hold { get; set; }

        [Description("The value of the model's entry key on the transaction.")]
        [Key(7)]
        public string? EntryKeyValue { get; set; }

        [Description("Name of the Model that processed the transaction.")]
        [Key(8)]
        public string? ModelName { get; set; }

        [Description("The tag names the transaction carries.")]
        [Key(9)]
        public List<string> Tags { get; set; } = [];

        [Description("The activation rules the transaction matched, as far as the caller's roles may see them.")]
        [Key(10)]
        public List<CaseKeyJournalTransactionActivationDto> Activations { get; set; } = [];

        [Description("The values the caller's roles may see, each with the group it belongs to.")]
        [Key(11)]
        public List<CaseKeyJournalTransactionValueDto> Values { get; set; } = [];

        [Description("The identifiers on the transaction, with whether the journal can be pivoted to each.")]
        [Key(12)]
        public List<CaseKeyJournalTransactionKeyDto> Keys { get; set; } = [];

        [Description("What each model produced for the transaction.")]
        [Key(13)]
        public List<CaseKeyJournalAdaptationDto> Adaptations { get; set; } = [];
    }
}