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
    [Description("What fired across the transactions of a journal view, for one rule or one model, with the " +
                 "transaction it is anchored on.")]
    [MessagePackObject]
    public class CaseKeyJournalActivationCardDto
    {
        [Description("What the card is for as an integer: 1 Rule for an activation rule, 2 Model for an exhaustive, " +
                     "advanced analytics or HTTP adaptation model.")]
        [Key(0)]
        public int KindId { get; set; }

        [Description(
            "For a model, where it comes from as an integer: 1 Exhaustive, 2 Advanced, 3 Http. Empty for a rule.")]
        [Key(1)]
        public int? SourceId { get; set; }

        [Description("Name of the activation rule or the model.")]
        [Key(2)]
        public string Name { get; set; } = string.Empty;

        [Description("A plain-language label for it, when the engine recorded one.")]
        [Key(3)]
        public string? HumanLabel { get; set; }

        [Description("How many transactions of the view it fired on.")]
        [Key(4)]
        public int Fired { get; set; }

        [Description("True when an override forced it on the anchor transaction.")]
        [Key(5)]
        public bool Forced { get; set; }

        [Description("The archive id of the latest transaction it fired on.")]
        [Key(6)]
        public long AnchorId { get; set; }

        [Description("The reference date of the anchor transaction (UTC).")]
        [Key(7)]
        public DateTimeOffset? AnchorDate { get; set; }

        [Description("For a model, the score on the anchor transaction.")]
        [Key(8)]
        public double? Value { get; set; }

        [Description("For a model, the threshold its score is compared with.")]
        [Key(9)]
        public double? Threshold { get; set; }

        [Description("True when the score is a calibrated probability, the only score that may be called one.")]
        [Key(10)]
        public bool Calibrated { get; set; }

        [Description("For a calibrated probability, the band its value falls in: 1 Unlikely, 2 Possible, 3 Likely, " +
                     "4 Very likely.")]
        [Key(11)]
        public int? BandId { get; set; }

        [Description("For a calibrated model, how often the reliability band holding the score was observed true.")]
        [Key(12)]
        public double? ObservedRate { get; set; }

        [Description("For a calibrated model, the rate the reliability band holding the score predicts.")]
        [Key(13)]
        public double? ExpectedRate { get; set; }

        [Description(
            "For a calibrated model, how many validation cases the reliability band holding the score rests on.")]
        [Key(14)]
        public int? BandSample { get; set; }

        [Description("The model name and version as it scored, when the engine recorded them.")]
        [Key(15)]
        public string? ModelName { get; set; }

        [Description("The model version as it scored, when the engine recorded it.")]
        [Key(16)]
        public string? ModelVersion { get; set; }

        [Description("The largest contributions, up to four, with negative ones always kept.")]
        [Key(17)]
        public List<CaseKeyJournalActivationDriverDto> Drivers { get; set; } = [];

        [Description("How many further visible inputs contributed.")]
        [Key(18)]
        public int OtherDrivers { get; set; }

        [Description("For a rule, the counters, abstractions, fields and other entities its text reads, with the " +
                     "values they had on the anchor transaction.")]
        [Key(19)]
        public List<CaseKeyJournalActivationPathDto> Path { get; set; } = [];

        [Description("For a rule, how many inputs the caller's roles may not see.")]
        [Key(20)]
        public int HiddenPath { get; set; }

        [Description("True when the rule matched in shadow mode on the anchor transaction, so had no effect.")]
        [Key(21)]
        public bool Shadow { get; set; }
    }
}